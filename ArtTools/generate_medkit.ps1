# Medkit placeholder icon: white box with red cross
Add-Type -AssemblyName System.Drawing

$artDir = Join-Path $PSScriptRoot "..\Assets\Resources\Art"
$bmp = New-Object System.Drawing.Bitmap(40, 40)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias

function RR([single]$x, [single]$y, [single]$w, [single]$h, [single]$r) {
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $r * 2
    $path.AddArc($x, $y, $d, $d, 180, 90)
    $path.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $path.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $path.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    $path
}

$box = RR 4 6 32 30 6
$white = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(245, 245, 245))
$g.FillPath($white, $box)
$pen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(90, 90, 90), 3)
$g.DrawPath($pen, $box)

# handle
$g.DrawRectangle($pen, 14, 2, 12, 6)

# red cross
$red = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(220, 55, 55))
$g.FillRectangle($red, 16, 12, 8, 20)
$g.FillRectangle($red, 10, 18, 20, 8)

$g.Dispose()
$bmp.Save((Join-Path $artDir "medkit.png"), [System.Drawing.Imaging.ImageFormat]::Png)
$bmp.Dispose()
Write-Host "OK medkit.png"
