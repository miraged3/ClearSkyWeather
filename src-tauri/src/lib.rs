use serde::{Deserialize, Serialize};
use std::fs::{self, OpenOptions};
use std::io::Write;
use std::path::PathBuf;
use std::sync::atomic::{AtomicBool, Ordering};
use tauri::{
    menu::{CheckMenuItemBuilder, Menu, MenuBuilder, MenuItemBuilder, SubmenuBuilder},
    tray::{MouseButton, MouseButtonState, TrayIconBuilder, TrayIconEvent},
    Emitter, Manager, WindowEvent,
};
use tauri_plugin_autostart::ManagerExt as AutostartExt;
use tauri_plugin_notification::NotificationExt;
use tauri_plugin_opener::OpenerExt;

const SECRET_SERVICE: &str = "com.mirage.clearskyweather";

struct TrayBehaviorState {
    minimize_to_tray: AtomicBool,
}

impl Default for TrayBehaviorState {
    fn default() -> Self {
        Self {
            minimize_to_tray: AtomicBool::new(true),
        }
    }
}

#[derive(Deserialize)]
#[serde(rename_all = "camelCase")]
struct TrayCityItem {
    id: String,
    label: String,
}

#[derive(Serialize)]
struct DeviceCoordinates {
    latitude: f64,
    longitude: f64,
}

fn validate_secret_key(key: &str) -> Result<&str, String> {
    match key {
        "qweatherApiKey" | "wuPwsApiKey" => Ok(key),
        _ => Err("Unsupported secret key".to_string()),
    }
}

#[tauri::command]
fn get_secret(key: String) -> Result<Option<String>, String> {
    let valid_key = validate_secret_key(&key)?;
    let entry = keyring::Entry::new(SECRET_SERVICE, valid_key).map_err(|e| e.to_string())?;
    match entry.get_password() {
        Ok(val) => Ok(Some(val)),
        Err(keyring::Error::NoEntry) => Ok(None),
        Err(e) => Err(e.to_string()),
    }
}

#[tauri::command]
fn set_secret(key: String, value: String) -> Result<(), String> {
    let valid_key = validate_secret_key(&key)?;
    let entry = keyring::Entry::new(SECRET_SERVICE, valid_key).map_err(|e| e.to_string())?;
    entry.set_password(&value).map_err(|e| e.to_string())
}

#[tauri::command]
fn delete_secret(key: String) -> Result<(), String> {
    let valid_key = validate_secret_key(&key)?;
    let entry = keyring::Entry::new(SECRET_SERVICE, valid_key).map_err(|e| e.to_string())?;
    match entry.delete_credential() {
        Ok(()) | Err(keyring::Error::NoEntry) => Ok(()),
        Err(e) => Err(e.to_string()),
    }
}

#[tauri::command]
fn set_minimize_to_tray(enabled: bool, state: tauri::State<'_, TrayBehaviorState>) {
    state.minimize_to_tray.store(enabled, Ordering::Relaxed);
}

fn build_tray_menu(
    app: &tauri::AppHandle,
    is_zh: bool,
    cities: &[TrayCityItem],
    active_city_id: &str,
) -> tauri::Result<Menu<tauri::Wry>> {
    let show_text = if is_zh { "显示主窗口" } else { "Show Window" };
    let refresh_text = if is_zh { "立即刷新" } else { "Refresh Now" };
    let switch_text = if is_zh { "切换城市" } else { "Switch City" };
    let quit_text = if is_zh { "退出" } else { "Quit" };

    let show_item = MenuItemBuilder::with_id("show", show_text).build(app)?;
    let refresh_item = MenuItemBuilder::with_id("refresh", refresh_text).build(app)?;
    let quit_item = MenuItemBuilder::with_id("quit", quit_text).build(app)?;

    if cities.is_empty() {
        return MenuBuilder::new(app)
            .items(&[&show_item, &refresh_item])
            .separator()
            .item(&quit_item)
            .build();
    }

    let mut submenu_builder = SubmenuBuilder::with_id(app, "cities-submenu", switch_text);
    for city in cities.iter().take(10) {
        let item = CheckMenuItemBuilder::with_id(format!("city:{}", city.id), &city.label)
            .checked(city.id == active_city_id)
            .build(app)?;
        submenu_builder = submenu_builder.item(&item);
    }
    let cities_submenu = submenu_builder.build()?;

    MenuBuilder::new(app)
        .items(&[&show_item, &refresh_item, &cities_submenu])
        .separator()
        .item(&quit_item)
        .build()
}

#[tauri::command]
fn update_tray_locale(is_zh: bool, app: tauri::AppHandle) {
    let tooltip_text = if is_zh {
        "晴空天气"
    } else {
        "ClearSky Weather"
    };
    if let Some(tray) = app.tray_by_id("main-tray") {
        if let Ok(menu) = build_tray_menu(&app, is_zh, &[], "") {
            let _ = tray.set_menu(Some(menu));
        }
        let _ = tray.set_tooltip(Some(tooltip_text));
    }
}

#[tauri::command]
fn update_tray_weather(
    is_zh: bool,
    tooltip: String,
    cities: Vec<TrayCityItem>,
    active_city_id: String,
    app: tauri::AppHandle,
) {
    if let Some(tray) = app.tray_by_id("main-tray") {
        if let Ok(menu) = build_tray_menu(&app, is_zh, &cities, &active_city_id) {
            let _ = tray.set_menu(Some(menu));
        }
        let _ = tray.set_tooltip(Some(tooltip));
    }
}

#[tauri::command]
fn get_autostart_enabled(app: tauri::AppHandle) -> Result<bool, String> {
    app.autolaunch().is_enabled().map_err(|e| e.to_string())
}

#[tauri::command]
fn set_autostart_enabled(enabled: bool, app: tauri::AppHandle) -> Result<bool, String> {
    let manager = app.autolaunch();
    if enabled {
        manager.enable().map_err(|e| e.to_string())?;
    } else {
        manager.disable().map_err(|e| e.to_string())?;
    }
    manager.is_enabled().map_err(|e| e.to_string())
}

#[tauri::command]
fn send_weather_notification(
    title: String,
    body: String,
    app: tauri::AppHandle,
) -> Result<(), String> {
    app.notification()
        .builder()
        .title(title)
        .body(body)
        .show()
        .map_err(|e| e.to_string())
}

#[tauri::command]
fn get_app_log_path(app: tauri::AppHandle) -> Result<String, String> {
    let dir = app.path().app_log_dir().map_err(|e| e.to_string())?;
    Ok(dir.join("clearsky.log").to_string_lossy().to_string())
}

#[tauri::command]
fn write_app_log(level: String, scope: String, message: String, app: tauri::AppHandle) {
    let line = format!("[{level}] [{scope}] {message}");
    eprintln!("[ClearSky]{line}");

    if let Ok(log_dir) = app.path().app_log_dir() {
        let _ = fs::create_dir_all(&log_dir);
        let log_path: PathBuf = log_dir.join("clearsky.log");
        if let Ok(meta) = fs::metadata(&log_path) {
            if meta.len() > 1024 * 1024 {
                let _ = fs::rename(&log_path, log_dir.join("clearsky.log.old"));
            }
        }
        if let Ok(mut file) = OpenOptions::new().create(true).append(true).open(&log_path) {
            let secs = std::time::SystemTime::now()
                .duration_since(std::time::UNIX_EPOCH)
                .map(|d| d.as_secs())
                .unwrap_or(0);
            let _ = writeln!(file, "[{secs}] {line}");
        }
    }
}

#[tauri::command]
fn open_external_url(url: String, app: tauri::AppHandle) -> Result<(), String> {
    if !url.starts_with("https://") && !url.starts_with("http://") {
        return Err("Only http/https URLs are supported".to_string());
    }

    app.opener()
        .open_url(url, None::<&str>)
        .map_err(|e| e.to_string())
}

#[cfg(target_os = "windows")]
#[tauri::command]
async fn get_device_location() -> Result<DeviceCoordinates, String> {
    use windows::Devices::Geolocation::{GeolocationAccessStatus, Geolocator};

    let access = Geolocator::RequestAccessAsync()
        .map_err(|e| e.to_string())?
        .await
        .map_err(|e| e.to_string())?;

    if access != GeolocationAccessStatus::Allowed {
        return Err("Location access denied".to_string());
    }

    let locator = Geolocator::new().map_err(|e| e.to_string())?;
    let pos = locator
        .GetGeopositionAsync()
        .map_err(|e| e.to_string())?
        .await
        .map_err(|e| e.to_string())?;

    let coord = pos.Coordinate().map_err(|e| e.to_string())?;
    let point = coord.Point().map_err(|e| e.to_string())?;
    let basic = point.Position().map_err(|e| e.to_string())?;

    Ok(DeviceCoordinates {
        latitude: basic.Latitude,
        longitude: basic.Longitude,
    })
}

#[cfg(target_os = "linux")]
#[tauri::command]
async fn get_device_location() -> Result<DeviceCoordinates, String> {
    use ashpd::desktop::location::{Accuracy, LocationProxy};
    use futures_util::StreamExt;
    use std::time::Duration;

    let proxy = LocationProxy::new()
        .await
        .map_err(|e| format!("Failed to connect to location portal: {e}"))?;

    let session = proxy
        .create_session(None, None, Some(Accuracy::City))
        .await
        .map_err(|e| format!("Failed to create location session: {e}"))?;

    let mut stream = match proxy.receive_location_updated().await {
        Ok(stream) => stream,
        Err(e) => {
            let _ = session.close().await;
            return Err(format!("Failed to subscribe to location updates: {e}"));
        }
    };

    if let Err(e) = proxy.start(&session, None).await {
        let _ = session.close().await;
        return Err(format!("Failed to start location session: {e}"));
    }

    let result = match tokio::time::timeout(Duration::from_secs(8), stream.next()).await {
        Ok(Some(location)) => Ok(DeviceCoordinates {
            latitude: location.latitude(),
            longitude: location.longitude(),
        }),
        Ok(None) => Err("Location stream ended without coordinates".to_string()),
        Err(_) => Err("Timed out waiting for location update".to_string()),
    };

    let _ = session.close().await;
    result
}

#[cfg(not(any(target_os = "windows", target_os = "linux")))]
#[tauri::command]
async fn get_device_location() -> Result<DeviceCoordinates, String> {
    Err("Native geolocation is only implemented on Windows and Linux".to_string())
}

fn show_main_window<R: tauri::Runtime>(app: &tauri::AppHandle<R>) {
    if let Some(win) = app.get_webview_window("main") {
        let _ = win.unminimize();
        let _ = win.show();
        let _ = win.set_focus();
    }
}

#[cfg_attr(mobile, tauri::mobile_entry_point)]
pub fn run() {
    tauri::Builder::default()
        .plugin(tauri_plugin_single_instance::init(|app, _args, _cwd| {
            show_main_window(app);
        }))
        .plugin(tauri_plugin_opener::init())
        .plugin(tauri_plugin_notification::init())
        .plugin(tauri_plugin_window_state::Builder::default().build())
        .plugin(tauri_plugin_autostart::init(
            tauri_plugin_autostart::MacosLauncher::LaunchAgent,
            Some(vec!["--autostart"]),
        ))
        .manage(TrayBehaviorState::default())
        .setup(|app| {
            let handle = app.handle();
            let menu = build_tray_menu(handle, false, &[], "")?;

            let mut tray_builder = TrayIconBuilder::with_id("main-tray")
                .tooltip("ClearSky Weather")
                .menu(&menu)
                .show_menu_on_left_click(false)
                .on_menu_event(|app, event| {
                    let id = event.id().as_ref();
                    if id == "show" {
                        show_main_window(app);
                    } else if id == "refresh" {
                        let _ = app.emit("tray:refresh", ());
                    } else if id == "quit" {
                        app.exit(0);
                    } else if let Some(city_id) = id.strip_prefix("city:") {
                        let _ = app.emit("tray:select-city", city_id);
                    }
                })
                .on_tray_icon_event(|tray, event| {
                    if let TrayIconEvent::Click {
                        button: MouseButton::Left,
                        button_state: MouseButtonState::Up,
                        ..
                    } = event
                    {
                        let app = tray.app_handle();
                        if let Some(win) = app.get_webview_window("main") {
                            let visible = win.is_visible().unwrap_or(false);
                            let minimized = win.is_minimized().unwrap_or(false);
                            if visible && !minimized {
                                let _ = win.hide();
                            } else {
                                show_main_window(app);
                            }
                        }
                    }
                });

            if let Some(icon) = app.default_window_icon() {
                tray_builder = tray_builder.icon(icon.clone());
            }

            tray_builder.build(app)?;

            if std::env::args().any(|arg| arg == "--autostart") {
                if let Some(win) = app.get_webview_window("main") {
                    let _ = win.hide();
                }
            }

            Ok(())
        })
        .on_window_event(|window, event| {
            if let WindowEvent::CloseRequested { api, .. } = event {
                let state = window.state::<TrayBehaviorState>();
                if state.minimize_to_tray.load(Ordering::Relaxed) {
                    api.prevent_close();
                    let _ = window.hide();
                }
            }
        })
        .invoke_handler(tauri::generate_handler![
            get_device_location,
            get_secret,
            set_secret,
            delete_secret,
            set_minimize_to_tray,
            update_tray_locale,
            update_tray_weather,
            get_autostart_enabled,
            set_autostart_enabled,
            send_weather_notification,
            get_app_log_path,
            write_app_log,
            open_external_url
        ])
        .run(tauri::generate_context!())
        .expect("error while running tauri application");
}
