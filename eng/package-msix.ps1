param(
  [string]$Version,
  [ValidateSet("x64", "arm64")]
  [string]$Arch = "x64",
  [string]$ExePath,
  [string]$X64ExePath,
  [string]$Arm64ExePath,
  [string]$OutputDir,
  [switch]$Bundle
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

$iconsDir = Join-Path $repoRoot "src-tauri\icons"
$manifestTemplate = Get-Content -Raw -Encoding UTF8 (Join-Path $PSScriptRoot "msix\AppxManifest.xml")

function New-ArchMsix {
  param(
    [string]$TargetArch,
    [string]$BinaryPath,
    [string]$DestDir
  )

  if (-not (Test-Path $BinaryPath)) {
    throw "Executable for '$TargetArch' not found at '$BinaryPath'."
  }

  $stagingDir = Join-Path $repoRoot "src-tauri\target\release\msix-staging-$TargetArch"
  if (Test-Path $stagingDir) {
    Remove-Item -Recurse -Force $stagingDir
  }

  $assetsDir = Join-Path $stagingDir "Assets"
  New-Item -ItemType Directory -Force -Path $assetsDir | Out-Null

  Copy-Item $BinaryPath (Join-Path $stagingDir "clearsky-weather.exe")

  foreach ($iconName in @("StoreLogo.png", "Square44x44Logo.png", "Square150x150Logo.png")) {
    $srcIcon = Join-Path $iconsDir $iconName
    if (-not (Test-Path $srcIcon)) {
      throw "Required Store icon missing: '$srcIcon'"
    }
    Copy-Item $srcIcon (Join-Path $assetsDir $iconName)
  }

  $manifestRendered = $manifestTemplate.Replace("__VERSION__", $Version).Replace("__ARCH__", $TargetArch)
  $manifestDest = Join-Path $stagingDir "AppxManifest.xml"
  [System.IO.File]::WriteAllText($manifestDest, $manifestRendered, (New-Object System.Text.UTF8Encoding($false)))

  $msixPath = Join-Path $DestDir "ClearSkyWeather_${Version}_${TargetArch}.msix"
  & $makeAppx pack /d $stagingDir /p $msixPath /o
  if ($LASTEXITCODE -ne 0) {
    throw "makeappx.exe pack ($TargetArch) failed with exit code $LASTEXITCODE"
  }

  Remove-Item -Recurse -Force $stagingDir
  return $msixPath
}

function Resolve-ArchExe {
  param([string]$TargetArch, [string]$ExplicitPath)
  if ($ExplicitPath) { return $ExplicitPath }
  if ($TargetArch -eq "x64") {
    $targetTriplePath = Join-Path $repoRoot "src-tauri\target\x86_64-pc-windows-msvc\release\clearsky-weather.exe"
    if (Test-Path $targetTriplePath) { return $targetTriplePath }
    return Join-Path $repoRoot "src-tauri\target\release\clearsky-weather.exe"
  }
  return Join-Path $repoRoot "src-tauri\target\aarch64-pc-windows-msvc\release\clearsky-weather.exe"
}

if ($Bundle) {
  $bundleInputDir = Join-Path $repoRoot "src-tauri\target\release\msix-bundle-input"
  if (Test-Path $bundleInputDir) {
    Remove-Item -Recurse -Force $bundleInputDir
  }
  New-Item -ItemType Directory -Force -Path $bundleInputDir | Out-Null

  $x64Bin = Resolve-ArchExe -TargetArch "x64" -ExplicitPath $X64ExePath
  $arm64Bin = Resolve-ArchExe -TargetArch "arm64" -ExplicitPath $Arm64ExePath

  $null = New-ArchMsix -TargetArch "x64" -BinaryPath $x64Bin -DestDir $bundleInputDir
  $null = New-ArchMsix -TargetArch "arm64" -BinaryPath $arm64Bin -DestDir $bundleInputDir

  $bundlePath = Join-Path $OutputDir "ClearSkyWeather_${Version}_x64_arm64.msixbundle"
  & $makeAppx bundle /bv $Version /d $bundleInputDir /p $bundlePath /o
  if ($LASTEXITCODE -ne 0) {
    throw "makeappx.exe bundle failed with exit code $LASTEXITCODE"
  }

  Remove-Item -Recurse -Force $bundleInputDir
  Write-Host "MSIX bundle created: $bundlePath"
} else {
  $binPath = Resolve-ArchExe -TargetArch $Arch -ExplicitPath $ExePath
  $msixPath = New-ArchMsix -TargetArch $Arch -BinaryPath $binPath -DestDir $OutputDir
  Write-Host "MSIX package created: $msixPath"
}
