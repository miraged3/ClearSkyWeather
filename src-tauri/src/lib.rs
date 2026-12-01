use serde::Serialize;
use std::sync::atomic::{AtomicBool, Ordering};
use tauri::{
    menu::MenuBuilder,
    tray::{MouseButton, MouseButtonState, TrayIconBuilder, TrayIconEvent},
    Manager, WindowEvent,
};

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

#[derive(Serialize)]
struct DeviceCoordinates {
    latitude: f64,
    longitude: f64,
}

#[tauri::command]
fn set_minimize_to_tray(enabled: bool, state: tauri::State<'_, TrayBehaviorState>) {
    state.minimize_to_tray.store(enabled, Ordering::Relaxed);
}

#[tauri::command]
fn open_external_url(url: String) -> Result<(), String> {
    if !url.starts_with("https://") && !url.starts_with("http://") {
        return Err("Only http/https URLs are supported".to_string());
    }

    #[cfg(target_os = "windows")]
    {
        use std::os::windows::process::CommandExt;
        const CREATE_NO_WINDOW: u32 = 0x0800_0000;
        std::process::Command::new("rundll32")
            .args(["url.dll,FileProtocolHandler", &url])
            .creation_flags(CREATE_NO_WINDOW)
            .spawn()
            .map_err(|e| e.to_string())?;
    }

    #[cfg(target_os = "macos")]
    {
        std::process::Command::new("open")
            .arg(&url)
            .spawn()
            .map_err(|e| e.to_string())?;
    }

    #[cfg(all(unix, not(target_os = "macos")))]
    {
        std::process::Command::new("xdg-open")
            .arg(&url)
            .spawn()
            .map_err(|e| e.to_string())?;
    }

    Ok(())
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
        .manage(TrayBehaviorState::default())
        .setup(|app| {
            let menu = MenuBuilder::new(app)
                .text("show", "显示主窗口")
                .text("quit", "退出")
                .build()?;

            let mut tray_builder = TrayIconBuilder::with_id("main-tray")
                .tooltip("晴空天气")
                .menu(&menu)
                .show_menu_on_left_click(false)
                .on_menu_event(|app, event| match event.id().as_ref() {
                    "show" => show_main_window(app),
                    "quit" => app.exit(0),
                    _ => {}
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
            set_minimize_to_tray,
            open_external_url
        ])
        .run(tauri::generate_context!())
        .expect("error while running tauri application");
}
