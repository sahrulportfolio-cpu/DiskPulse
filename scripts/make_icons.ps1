$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$assetsDir = Join-Path $root 'assets'
New-Item -ItemType Directory -Path $assetsDir -Force | Out-Null

$srcPath = Join-Path $assetsDir 'source_icon.jpg'
if (-not (Test-Path $srcPath)) {
    throw "Missing source icon at $srcPath"
}

$srcImg = [System.Drawing.Image]::FromFile($srcPath)

# Crop snugly around the squircle inside the 1024x1024 image (X=96..928, Y=104..936 => 832x832)
$cropRect = New-Object System.Drawing.Rectangle(96, 104, 832, 832)

function Render-MaskedSquircle([System.Drawing.Image]$img, [System.Drawing.Rectangle]$crop, [int]$size) {
    $bmp = New-Object System.Drawing.Bitmap($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
    $g.Clear([System.Drawing.Color]::Transparent)

    # Rounded squircle clip matching the uploaded icon's corner curvature (~22% radius)
    $r = [int][Math]::Round($size * 0.215)
    $d = $r * 2
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $path.AddArc(0, 0, $d, $d, 180, 90)
    $path.AddArc($size - $d, 0, $d, $d, 270, 90)
    $path.AddArc($size - $d, $size - $d, $d, $d, 0, 90)
    $path.AddArc(0, $size - $d, $d, $d, 90, 90)
    $path.CloseFigure()

    $g.SetClip($path)
    $destRect = New-Object System.Drawing.Rectangle(0, 0, $size, $size)
    $g.DrawImage($img, $destRect, $crop, [System.Drawing.GraphicsUnit]::Pixel)
    $g.ResetClip()

    # Subtle 1px crisp glass rim so the icon edge never looks jagged on dark or light desktops
    if ($size -ge 32) {
        $rimPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(45, 255, 255, 255), 1.0)
        $g.DrawPath($rimPen, $path)
        $rimPen.Dispose()
    }

    $path.Dispose()
    $g.Dispose()
    return $bmp
}

# Save crisp 256x256 PNG for UI branding & installer hero
$png256 = Render-MaskedSquircle $srcImg $cropRect 256
$pngOut = Join-Path $assetsDir 'DiskPulse.png'
$png256.Save($pngOut, [System.Drawing.Imaging.ImageFormat]::Png)
$png256.Dispose()

# Build multi-resolution Windows ICO (16, 24, 32, 48, 64, 128, 256) with PNG-compressed frames
$sizes = @(16, 24, 32, 48, 64, 128, 256)
$frames = @()
foreach ($sz in $sizes) {
    $b = Render-MaskedSquircle $srcImg $cropRect $sz
    $ms = New-Object System.IO.MemoryStream
    $b.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $frames += ,@($sz, $ms.ToArray())
    $ms.Dispose()
    $b.Dispose()
}
$srcImg.Dispose()

$icoOut = Join-Path $assetsDir 'DiskPulse.ico'
$fs = [System.IO.File]::Open($icoOut, [System.IO.FileMode]::Create)
$bw = New-Object System.IO.BinaryWriter($fs)
$bw.Write([UInt16]0)                 # reserved
$bw.Write([UInt16]1)                 # type = ICO
$bw.Write([UInt16]$frames.Count)     # image count

$offset = 6 + (16 * $frames.Count)
foreach ($f in $frames) {
    $sz = $f[0]
    $bytes = $f[1]
    $dimByte = if ($sz -ge 256) { [Byte]0 } else { [Byte]$sz }
    $bw.Write($dimByte)              # width
    $bw.Write($dimByte)              # height
    $bw.Write([Byte]0)               # color palette
    $bw.Write([Byte]0)               # reserved
    $bw.Write([UInt16]1)             # planes
    $bw.Write([UInt16]32)            # bpp
    $bw.Write([UInt32]$bytes.Length) # bytes in resource
    $bw.Write([UInt32]$offset)       # image offset
    $offset += $bytes.Length
}
foreach ($f in $frames) {
    $bw.Write($f[1])
}
$bw.Dispose()
$fs.Dispose()

Write-Output ("ICON OK: {0} ({1:0.0} KB), {2} ({3:0.0} KB)" -f $pngOut, ((Get-Item $pngOut).Length/1KB), $icoOut, ((Get-Item $icoOut).Length/1KB))
