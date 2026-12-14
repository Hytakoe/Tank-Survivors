# Генерация спрайтов-заглушек для игры «Танки: Выживание»
# Спрайты рисуются почти белыми, чтобы их можно было окрашивать через SpriteRenderer.color
Add-Type -AssemblyName System.Drawing

$artDir = Join-Path $PSScriptRoot "..\Assets\Resources\Art"
New-Item -ItemType Directory -Force -Path $artDir | Out-Null

function New-Canvas([int]$w, [int]$h) {
    $bmp = New-Object System.Drawing.Bitmap($w, $h)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    @{ Bmp = $bmp; G = $g }
}

function Save-Canvas($c, [string]$name) {
    $c.Bmp.Save((Join-Path $artDir $name), [System.Drawing.Imaging.ImageFormat]::Png)
    $c.G.Dispose(); $c.Bmp.Dispose()
    Write-Host ("OK  " + $name)
}

function B([int]$r, [int]$g, [int]$b, [int]$a = 255) {
    New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb($a, $r, $g, $b))
}

function P([int]$r, [int]$g, [int]$b, [single]$w = 3) {
    New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb($r, $g, $b), $w)
}

function RoundRect([single]$x, [single]$y, [single]$w, [single]$h, [single]$r) {
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $r * 2
    $path.AddArc($x, $y, $d, $d, 180, 90)
    $path.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $path.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $path.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    $path
}

# ---------- Корпус танка (основа с гусеницами) ----------
$c = New-Canvas 128 128
$c.G.FillRectangle((B 62 66 60), 6, 4, 26, 120)
$c.G.FillRectangle((B 62 66 60), 96, 4, 26, 120)
$linkPen = P 98 104 94 3
for ($y = 10; $y -lt 120; $y += 12) {
    $c.G.DrawLine($linkPen, 8, $y, 30, $y)
    $c.G.DrawLine($linkPen, 98, $y, 120, $y)
}
$body = RoundRect 24 6 80 116 12
$c.G.FillPath((B 235 235 230), $body)
$c.G.DrawPath((P 55 58 52 4), $body)
$chev = New-Object System.Drawing.PointF[] 3
$chev[0] = [System.Drawing.PointF]::new(64, 14)
$chev[1] = [System.Drawing.PointF]::new(76, 34)
$chev[2] = [System.Drawing.PointF]::new(52, 34)
$c.G.FillPolygon((B 252 252 248), $chev)
Save-Canvas $c "hull.png"

# ---------- Башня ----------
$c = New-Canvas 96 96
$c.G.FillEllipse((B 238 238 233), 7, 7, 82, 82)
$c.G.DrawEllipse((P 55 58 52 4), 7, 7, 82, 82)
$c.G.FillEllipse((B 205 205 200), 30, 30, 36, 36)
$c.G.DrawEllipse((P 55 58 52 3), 30, 30, 36, 36)
Save-Canvas $c "turret.png"

# ---------- Пушка (рисуется в верхней половине, пивот по центру = основание) ----------
$c = New-Canvas 64 128
$c.G.FillRectangle((B 240 240 236), 23, 8, 18, 52)
$c.G.DrawRectangle((P 55 58 52 3), 23, 8, 18, 52)
$c.G.FillRectangle((B 240 240 236), 16, 2, 32, 12)
$c.G.DrawRectangle((P 55 58 52 3), 16, 2, 32, 12)
Save-Canvas $c "barrel.png"

# ---------- Враг: квадрат ----------
$c = New-Canvas 64 64
$rr = RoundRect 6 6 52 52 10
$c.G.FillPath((B 235 235 235), $rr)
$c.G.DrawPath((P 60 60 60 3), $rr)
Save-Canvas $c "enemy_square.png"

# ---------- Враг: треугольник ----------
$c = New-Canvas 72 72
$tri = New-Object System.Drawing.PointF[] 3
$tri[0] = [System.Drawing.PointF]::new(36, 6)
$tri[1] = [System.Drawing.PointF]::new(66, 64)
$tri[2] = [System.Drawing.PointF]::new(6, 64)
$c.G.FillPolygon((B 235 235 235), $tri)
$c.G.DrawPolygon((P 60 60 60 3), $tri)
Save-Canvas $c "enemy_triangle.png"

# ---------- Враг: шестиугольник ----------
$c = New-Canvas 84 84
$hex = New-Object System.Drawing.PointF[] 6
for ($i = 0; $i -lt 6; $i++) {
    $a = [Math]::PI / 6 + $i * [Math]::PI / 3
    $hex[$i] = [System.Drawing.PointF]::new(42 + 38 * [Math]::Cos($a), 42 + 38 * [Math]::Sin($a))
}
$c.G.FillPolygon((B 235 235 235), $hex)
$c.G.DrawPolygon((P 60 60 60 3), $hex)
Save-Canvas $c "enemy_hex.png"

# ---------- Босс: восьмиугольник ----------
$c = New-Canvas 160 160
$oct = New-Object System.Drawing.PointF[] 8
for ($i = 0; $i -lt 8; $i++) {
    $a = [Math]::PI / 8 + $i * [Math]::PI / 4
    $oct[$i] = [System.Drawing.PointF]::new(80 + 72 * [Math]::Cos($a), 80 + 72 * [Math]::Sin($a))
}
$c.G.FillPolygon((B 235 235 235), $oct)
$c.G.DrawPolygon((P 50 50 50 5), $oct)
$c.G.DrawEllipse((P 50 50 50 4), 46, 46, 68, 68)
$c.G.FillEllipse((B 208 208 205), 62, 62, 36, 36)
Save-Canvas $c "enemy_boss.png"

# ---------- Кристалл опыта ----------
$c = New-Canvas 32 40
$rect = New-Object System.Drawing.Rectangle(2, 2, 28, 36)
$lb = New-Object System.Drawing.Drawing2D.LinearGradientBrush($rect, [System.Drawing.Color]::FromArgb(160, 248, 255), [System.Drawing.Color]::FromArgb(40, 140, 255), 90)
$gem = New-Object System.Drawing.PointF[] 4
$gem[0] = [System.Drawing.PointF]::new(16, 2)
$gem[1] = [System.Drawing.PointF]::new(30, 20)
$gem[2] = [System.Drawing.PointF]::new(16, 38)
$gem[3] = [System.Drawing.PointF]::new(2, 20)
$c.G.FillPolygon($lb, $gem)
$c.G.DrawPolygon((P 235 255 255 2), $gem)
$c.G.DrawLine((P 255 255 255 2), 12, 14, 16, 8)
Save-Canvas $c "gem_xp.png"

# ---------- Снаряд ----------
$c = New-Canvas 24 24
$c.G.FillEllipse((B 255 215 90 90), 2, 2, 20, 20)
$c.G.FillEllipse((B 255 246 190), 5, 5, 14, 14)
$c.G.DrawEllipse((P 235 160 60 2), 5, 5, 14, 14)
Save-Canvas $c "bullet.png"

# ---------- Иконка детали ----------
$c = New-Canvas 48 48
$rr = RoundRect 4 4 40 40 9
$c.G.FillPath((B 235 235 235), $rr)
$c.G.DrawPath((P 70 70 70 3), $rr)
foreach ($p in @(@(11, 11), @(33, 11), @(11, 33), @(33, 33))) {
    $c.G.FillEllipse((B 120 120 120), $p[0] - 2, $p[1] - 2, 5, 5)
}
$c.G.FillEllipse((B 202 202 198), 15, 15, 18, 18)
$c.G.DrawEllipse((P 70 70 70 2), 15, 15, 18, 18)
Save-Canvas $c "part_icon.png"

# ---------- Белая плашка для UI ----------
$c = New-Canvas 16 16
$c.G.FillRectangle((B 255 255 255), 0, 0, 16, 16)
Save-Canvas $c "ui_white.png"

Write-Host "Готово: $($artDir)"
