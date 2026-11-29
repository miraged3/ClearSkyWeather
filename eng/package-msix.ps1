param(
  [string]$Version,
  [string]$ExePath,
  [string]$OutputDir
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$tauriConfPath = Join-Path $repoRoot "src-tauri\tauri.conf.json"

if (-not $Version) {
  $tauriConf = Get-Content -Raw -Encoding UTF8 $tauriConfPath | ConvertFrom-Json
  $rawVersion = [string]$tauriConf.version
  $parts = $rawVersion.Split(".")
  while ($parts.Count -lt 4) {
    $parts += "0"
  }
  $Version = ($parts[0..3]) -join "."
}

if (-not $ExePath) {
  $ExePath = Join-Path $repoRoot "src-tauri\target\release\clearsky-weather.exe"
}
if (-not (Test-Path $ExePath)) {
  throw "Executable not found at '$ExePath'. Run 'pnpm tauri build' (or 'pnpm tauri build --no-bundle') first."
}

if (-not $OutputDir) {
  $OutputDir = Join-Path $repoRoot "src-tauri\target\release\bundle\msix"
}
New-Item -ItemType Directory -Force -Path $OutputDir | Out-Null

$makeAppx = $null
$cmd = Get-Command makeappx.exe -ErrorAction SilentlyContinue
if ($cmd) {
  $makeAppx = $cmd.Source
} else {
  $kitRoot = "${env:ProgramFiles(x86)}\Windows Kits\10\bin"
  if (Test-Path $kitRoot) {
    $found = Get-ChildItem -Path $kitRoot -Recurse -Filter "makeappx.exe" -ErrorAction SilentlyContinue |
      Where-Object { $_.FullName -match "\\x64\\makeappx\.exe$" } |
      Sort-Object FullName -Descending |
      Select-Object -First 1
    if ($found) {
      $makeAppx = $found.FullName
    }
  }
}

if (-not $makeAppx) {
  throw "makeappx.exe not found. Install the Windows 10/11 SDK."
}

$stagingDir = Join-Path $repoRoot "src-tauri\target\release\msix-staging"
if (Test-Path $stagingDir) {
  Remove-Item -Recurse -Force $stagingDir
}

$assetsDir = Join-Path $stagingDir "Assets"
New-Item -ItemType Directory -Force -Path $assetsDir | Out-Null

Copy-Item $ExePath (Join-Path $stagingDir "clearsky-weather.exe")

$iconsDir = Join-Path $repoRoot "src-tauri\icons"
foreach ($iconName in @("StoreLogo.png", "Square44x44Logo.png", "Square150x150Logo.png")) {
  $srcIcon = Join-Path $iconsDir $iconName
  if (-not (Test-Path $srcIcon)) {
    throw "Required Store icon missing: '$srcIcon'"
  }
  Copy-Item $srcIcon (Join-Path $assetsDir $iconName)
}

$manifestTemplate = Get-Content -Raw -Encoding UTF8 (Join-Path $PSScriptRoot "msix\AppxManifest.xml")
$manifestRendered = $manifestTemplate.Replace("__VERSION__", $Version)
$manifestDest = Join-Path $stagingDir "AppxManifest.xml"
[System.IO.File]::WriteAllText($manifestDest, $manifestRendered, (New-Object System.Text.UTF8Encoding($false)))

$msixPath = Join-Path $OutputDir "ClearSkyWeather_${Version}_x64.msix"
& $makeAppx pack /d $stagingDir /p $msixPath /o
if ($LASTEXITCODE -ne 0) {
  throw "makeappx.exe failed with exit code $LASTEXITCODE"
}

Remove-Item -Recurse -Force $stagingDir
Write-Host "MSIX package created: $msixPath"
