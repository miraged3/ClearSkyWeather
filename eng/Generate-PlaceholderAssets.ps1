param(
    [string]$OutputDirectory = (Join-Path $PSScriptRoot "..\src\ClearSky.Weather\Assets")
)

Add-Type -AssemblyName System.Drawing
[System.IO.Directory]::CreateDirectory($OutputDirectory) | Out-Null

function New-WeatherAsset {
    param([string]$Name, [int]$Width, [int]$Height)

    $bitmap = [System.Drawing.Bitmap]::new($Width, $Height)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $graphics.Clear([System.Drawing.Color]::FromArgb(21, 112, 239))

    $diameter = [Math]::Min($Width, $Height) * 0.42
    $x = ($Width - $diameter) / 2
    $y = ($Height - $diameter) / 2
    $brush = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(255, 223, 92))
    $graphics.FillEllipse($brush, $x, $y, $diameter, $diameter)

    $path = Join-Path $OutputDirectory $Name
    $bitmap.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $brush.Dispose()
    $graphics.Dispose()
    $bitmap.Dispose()
}

$assets = @(
    @{ Name = "StoreLogo"; Width = 50; Height = 50 },
    @{ Name = "Square44x44Logo"; Width = 44; Height = 44 },
    @{ Name = "Square150x150Logo"; Width = 150; Height = 150 },
    @{ Name = "Wide310x150Logo"; Width = 310; Height = 150 },
    @{ Name = "SplashScreen"; Width = 620; Height = 300 }
)

foreach ($asset in $assets) {
    New-WeatherAsset "$($asset.Name).png" $asset.Width $asset.Height

    foreach ($scale in @(125, 150, 200, 400)) {
        $width = [Math]::Round($asset.Width * $scale / 100)
        $height = [Math]::Round($asset.Height * $scale / 100)
        New-WeatherAsset "$($asset.Name).scale-$scale.png" $width $height
    }
}

foreach ($targetSize in @(16, 24, 32, 48, 256)) {
    New-WeatherAsset "Square44x44Logo.targetsize-$targetSize.png" $targetSize $targetSize
    New-WeatherAsset "Square44x44Logo.targetsize-$($targetSize)_altform-unplated.png" $targetSize $targetSize
}
