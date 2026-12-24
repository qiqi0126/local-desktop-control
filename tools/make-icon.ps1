# Redraws the 512x512 plugin icon deterministically.
# Writes: com.doubao/assets/icon.png and com.doubao/assets/icon.b64
# Usage: powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools\make-icon.ps1
Add-Type -AssemblyName System.Drawing
$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$assetDir = Join-Path $root 'com.doubao\assets'
if (-not (Test-Path -LiteralPath $assetDir)) { New-Item -ItemType Directory -Path $assetDir -Force | Out-Null }
$outPng = Join-Path $assetDir 'icon.png'
$outB64 = Join-Path $assetDir 'icon.b64'

$W = 512; $H = 512
$bmp = New-Object System.Drawing.Bitmap $W, $H, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
$g.Clear([System.Drawing.Color]::Transparent)

function New-RoundRectPath([float]$x, [float]$y, [float]$w, [float]$h, [float]$r) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $r * 2
    $p.AddArc($x, $y, $d, $d, 180, 90)
    $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $p.CloseFigure()
    return $p
}

# Background rounded square with diagonal gradient
$bgPath = New-RoundRectPath 8 8 496 496 104
$rect = New-Object System.Drawing.RectangleF(8, 8, 496, 496)
$grad = New-Object System.Drawing.Drawing2D.LinearGradientBrush($rect, [System.Drawing.Color]::FromArgb(255, 37, 99, 235), [System.Drawing.Color]::FromArgb(255, 124, 58, 237), 45.0)
$g.FillPath($grad, $bgPath)

# Inner glow
$glowPath = New-Object System.Drawing.Drawing2D.GraphicsPath
$glowPath.AddEllipse(120, 40, 380, 380)
$pgb = New-Object System.Drawing.Drawing2D.PathGradientBrush($glowPath)
$pgb.CenterColor = [System.Drawing.Color]::FromArgb(55, 255, 255, 255)
$pgb.SurroundColors = @([System.Drawing.Color]::FromArgb(0, 255, 255, 255))
$g.FillPath($pgb, $glowPath)

# Subtle grid
$gridPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(18, 255, 255, 255), 2)
for ($i = 1; $i -lt 8; $i++) {
    $g.DrawLine($gridPen, 40 + $i * 56, 30, 40 + $i * 56, 482)
    $g.DrawLine($gridPen, 30, 40 + $i * 56, 482, 40 + $i * 56)
}

# Screen glass fill
$screenPath = New-RoundRectPath 96 118 320 208 26
$g.FillPath((New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(52, 255, 255, 255))), $screenPath)

# Monitor outline and stand
$whitePen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 255, 255, 255), 18)
$whitePen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
$g.DrawPath($whitePen, $screenPath)
$g.DrawLine($whitePen, 256, 326, 256, 374)
$g.DrawLine($whitePen, 196, 380, 316, 380)

# Click ripples
$ringPen1 = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(210, 255, 255, 255), 9)
$ringPen2 = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(120, 255, 255, 255), 7)
$g.DrawEllipse($ringPen1, 288, 178, 64, 64)
$g.DrawEllipse($ringPen2, 258, 148, 124, 124)

# Cursor arrow
$pts = @(
    (New-Object System.Drawing.PointF(188, 158)),
    (New-Object System.Drawing.PointF(188, 286)),
    (New-Object System.Drawing.PointF(222, 252)),
    (New-Object System.Drawing.PointF(248, 312)),
    (New-Object System.Drawing.PointF(278, 298)),
    (New-Object System.Drawing.PointF(252, 240)),
    (New-Object System.Drawing.PointF(296, 236))
)
$cursorPath = New-Object System.Drawing.Drawing2D.GraphicsPath
$cursorPath.AddPolygon([System.Drawing.PointF[]]$pts)
$shadowBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(50, 20, 20, 80))
$g.TranslateTransform(5, 7)
$g.FillPath($shadowBrush, $cursorPath)
$g.ResetTransform()
$g.FillPath((New-Object System.Drawing.SolidBrush([System.Drawing.Color]::White)), $cursorPath)
$edgePen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 49, 46, 129), 8)
$edgePen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
$g.DrawPath($edgePen, $cursorPath)

# Accent dots
$g.FillEllipse((New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(235, 125, 249, 255))), 356, 132, 10, 10)
$g.FillEllipse((New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(180, 255, 255, 255))), 346, 146, 6, 6)

$g.Dispose()
$bmp.Save($outPng, [System.Drawing.Imaging.ImageFormat]::Png)
$bmp.Dispose()

$bytes = [System.IO.File]::ReadAllBytes($outPng)
[System.IO.File]::WriteAllText($outB64, [Convert]::ToBase64String($bytes), [System.Text.Encoding]::ASCII)
Write-Output ("icon generated: " + $outPng + " (" + $bytes.Length + " bytes); base64: " + $outB64)