param(
    [string]$ProjectRoot = (Split-Path -Parent $PSScriptRoot)
)

$ErrorActionPreference = "Stop"

Add-Type -AssemblyName System.Drawing

$assetsRoot = Join-Path $ProjectRoot "src\ClearSky.Weather\Assets"
$brandingRoot = Join-Path $ProjectRoot "eng\branding"
$masterPath = Join-Path $brandingRoot "clearsky-icon-master.png"

function New-Graphics([System.Drawing.Bitmap]$Bitmap) {
    $graphics = [System.Drawing.Graphics]::FromImage($Bitmap)
    $graphics.Clear([System.Drawing.Color]::Transparent)
    $graphics.CompositingMode = [System.Drawing.Drawing2D.CompositingMode]::SourceOver
    $graphics.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
    $graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
    return $graphics
}

function Save-Png(
    [System.Drawing.Bitmap]$Bitmap,
    [string]$Path
) {
    $stream = [System.IO.File]::Open(
        $Path,
        [System.IO.FileMode]::Create,
        [System.IO.FileAccess]::Write,
        [System.IO.FileShare]::None)
    try {
        $Bitmap.Save($stream, [System.Drawing.Imaging.ImageFormat]::Png)
    }
    finally {
        $stream.Dispose()
    }
}

function Export-ContainedAsset(
    [System.Drawing.Image]$SourceImage,
    [string]$Path,
    [int]$Width,
    [int]$Height,
    [double]$Fill = 1.0
) {
    $bitmap = [System.Drawing.Bitmap]::new(
        $Width,
        $Height,
        [System.Drawing.Imaging.PixelFormat]::Format32bppPArgb)
    $graphics = New-Graphics $bitmap
    try {
        $availableWidth = $Width * $Fill
        $availableHeight = $Height * $Fill
        $scale = [Math]::Min(
            $availableWidth / $SourceImage.Width,
            $availableHeight / $SourceImage.Height)
        $drawWidth = $SourceImage.Width * $scale
        $drawHeight = $SourceImage.Height * $scale
        $drawX = ($Width - $drawWidth) / 2
        $drawY = ($Height - $drawHeight) / 2

        $graphics.DrawImage(
            $SourceImage,
            [System.Drawing.RectangleF]::new($drawX, $drawY, $drawWidth, $drawHeight),
            [System.Drawing.RectangleF]::new(
                0,
                0,
                $SourceImage.Width,
                $SourceImage.Height),
            [System.Drawing.GraphicsUnit]::Pixel)
        Save-Png $bitmap $Path
    }
    finally {
        $graphics.Dispose()
        $bitmap.Dispose()
    }
}

$master = [System.Drawing.Image]::FromFile($masterPath)
try {
    $masterBitmap = [System.Drawing.Bitmap]::new($master)
    try {
        $marginSamples = @(
            $masterBitmap.GetPixel([Math]::Floor($master.Width / 12), [Math]::Floor($master.Height / 2)),
            $masterBitmap.GetPixel([Math]::Floor($master.Width * 11 / 12), [Math]::Floor($master.Height / 2)))
        if ($marginSamples.Where({ $_.A -gt 32 }).Count -gt 0) {
            throw "Brand master still contains an opaque background. Use the transparent sun-and-cloud master."
        }
    }
    finally {
        $masterBitmap.Dispose()
    }

    $squareAssets = @(
        @{ Name = "Square150x150Logo.png"; Size = 150 },
        @{ Name = "Square150x150Logo.scale-125.png"; Size = 188 },
        @{ Name = "Square150x150Logo.scale-150.png"; Size = 225 },
        @{ Name = "Square150x150Logo.scale-200.png"; Size = 300 },
        @{ Name = "Square150x150Logo.scale-400.png"; Size = 600 },
        @{ Name = "Square44x44Logo.png"; Size = 44 },
        @{ Name = "Square44x44Logo.scale-125.png"; Size = 55 },
        @{ Name = "Square44x44Logo.scale-150.png"; Size = 66 },
        @{ Name = "Square44x44Logo.scale-200.png"; Size = 88 },
        @{ Name = "Square44x44Logo.scale-400.png"; Size = 176 },
        @{ Name = "StoreLogo.png"; Size = 50 },
        @{ Name = "StoreLogo.scale-125.png"; Size = 62 },
        @{ Name = "StoreLogo.scale-150.png"; Size = 75 },
        @{ Name = "StoreLogo.scale-200.png"; Size = 100 },
        @{ Name = "StoreLogo.scale-400.png"; Size = 200 },
        @{ Name = "Square44x44Logo.targetsize-16.png"; Size = 16 },
        @{ Name = "Square44x44Logo.targetsize-24.png"; Size = 24 },
        @{ Name = "Square44x44Logo.targetsize-32.png"; Size = 32 },
        @{ Name = "Square44x44Logo.targetsize-48.png"; Size = 48 },
        @{ Name = "Square44x44Logo.targetsize-256.png"; Size = 256 })
    foreach ($asset in $squareAssets) {
        Export-ContainedAsset `
            $master `
            (Join-Path $assetsRoot $asset.Name) `
            $asset.Size `
            $asset.Size
    }

    foreach ($size in @(16, 24, 32, 48, 256)) {
        Export-ContainedAsset `
            $master `
            (Join-Path $assetsRoot "Square44x44Logo.targetsize-${size}_altform-unplated.png") `
            $size `
            $size
    }

    $wideAssets = @(
        @{ Name = "Wide310x150Logo.png"; Width = 310; Height = 150; Fill = 0.88 },
        @{ Name = "Wide310x150Logo.scale-125.png"; Width = 388; Height = 188; Fill = 0.88 },
        @{ Name = "Wide310x150Logo.scale-150.png"; Width = 465; Height = 225; Fill = 0.88 },
        @{ Name = "Wide310x150Logo.scale-200.png"; Width = 620; Height = 300; Fill = 0.88 },
        @{ Name = "Wide310x150Logo.scale-400.png"; Width = 1240; Height = 600; Fill = 0.88 },
        @{ Name = "SplashScreen.png"; Width = 620; Height = 300; Fill = 0.64 },
        @{ Name = "SplashScreen.scale-125.png"; Width = 775; Height = 375; Fill = 0.64 },
        @{ Name = "SplashScreen.scale-150.png"; Width = 930; Height = 450; Fill = 0.64 },
        @{ Name = "SplashScreen.scale-200.png"; Width = 1240; Height = 600; Fill = 0.64 },
        @{ Name = "SplashScreen.scale-400.png"; Width = 2480; Height = 1200; Fill = 0.64 })
    foreach ($asset in $wideAssets) {
        Export-ContainedAsset `
            $master `
            (Join-Path $assetsRoot $asset.Name) `
            $asset.Width `
            $asset.Height `
            $asset.Fill
    }

    Export-ContainedAsset `
        $master `
        (Join-Path $brandingRoot "clearsky-icon-preview.png") `
        1024 `
        1024
}
finally {
    $master.Dispose()
}

Write-Host "Generated ClearSky Weather brand assets from $masterPath"
