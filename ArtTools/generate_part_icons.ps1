# Placeholder icons for each tank part archetype (user will redraw these PNGs)
# ASCII-only on purpose. All shapes near-white so they can be tinted.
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

function Tri($c, [float[][]]$pts) {
    $arr = New-Object System.Drawing.PointF[] $pts.Count
    for ($i = 0; $i -lt $pts.Count; $i++) { $arr[$i] = [System.Drawing.PointF]::new($pts[$i][0], $pts[$i][1]) }
    $c.G.FillPolygon((B 235 235 230), $arr)
    $c.G.DrawPolygon((P 55 58 52 3), $arr)
}

$track = B 62 66 60

# ================= HULLS (64x64) =================

# standard
$c = New-Canvas 64 64
$c.G.FillRectangle($track, 6, 6, 14, 52); $c.G.FillRectangle($track, 44, 6, 14, 52)
$rr = RoundRect 16 8 32 48 6
$c.G.FillPath((B 235 235 230), $rr); $c.G.DrawPath((P 55 58 52 3), $rr)
Save-Canvas $c "icon_Hull_standard.png"

# light
$c = New-Canvas 64 64
$c.G.FillRectangle($track, 10, 6, 10, 52); $c.G.FillRectangle($track, 44, 6, 10, 52)
$rr = RoundRect 16 10 32 44 8
$c.G.FillPath((B 235 235 230), $rr); $c.G.DrawPath((P 55 58 52 3), $rr)
Save-Canvas $c "icon_Hull_light.png"

# scout_h
$c = New-Canvas 64 64
$c.G.FillRectangle($track, 6, 20, 8, 28); $c.G.FillRectangle($track, 50, 20, 8, 28)
Tri $c @(@(32, 4), @(52, 50), @(12, 50))
Save-Canvas $c "icon_Hull_scout_h.png"

# heavy
$c = New-Canvas 64 64
$c.G.FillRectangle($track, 4, 6, 16, 52); $c.G.FillRectangle($track, 44, 6, 16, 52)
$rr = RoundRect 16 8 32 48 4
$c.G.FillPath((B 235 235 230), $rr); $c.G.DrawPath((P 55 58 52 3), $rr)
$c.G.FillRectangle((B 252 252 248), 23, 17, 18, 30)
$c.G.DrawRectangle((P 55 58 52 2), 23, 17, 18, 30)
Save-Canvas $c "icon_Hull_heavy.png"

# fortress
$c = New-Canvas 64 64
$c.G.FillRectangle($track, 4, 4, 18, 56); $c.G.FillRectangle($track, 42, 4, 18, 56)
$rr = RoundRect 18 6 28 52 4
$c.G.FillPath((B 235 235 230), $rr); $c.G.DrawPath((P 55 58 52 3), $rr)
Tri $c @(@(32, 14), @(42, 26), @(22, 26)) | Out-Null
$c.G.FillRectangle((B 252 252 248), 24, 36, 16, 16)
Save-Canvas $c "icon_Hull_fortress.png"

# ================= TURRETS (48x48) =================

function TurretBase($c) {
    $c.G.FillEllipse((B 238 238 233), 4, 4, 40, 40)
    $c.G.DrawEllipse((P 55 58 52 3), 4, 4, 40, 40)
}

# standard
$c = New-Canvas 48 48
TurretBase $c
$c.G.FillEllipse((B 205 205 200), 16, 16, 16, 16)
$c.G.DrawEllipse((P 55 58 52 2), 16, 16, 16, 16)
Save-Canvas $c "icon_Turret_standard.png"

# fast
$c = New-Canvas 48 48
TurretBase $c
$c.G.FillEllipse((B 205 205 200), 19, 19, 10, 10)
$c.G.DrawLine((P 55 58 52 2), 8, 24, 14, 24)
$c.G.DrawLine((P 55 58 52 2), 34, 24, 40, 24)
Save-Canvas $c "icon_Turret_fast.png"

# sniper
$c = New-Canvas 48 48
TurretBase $c
$c.G.FillEllipse((B 235 235 230), 20, 8, 8, 8)
$c.G.DrawEllipse((P 55 58 52 2), 20, 8, 8, 8)
$c.G.DrawLine((P 55 58 52 2), 24, 16, 24, 32)
Save-Canvas $c "icon_Turret_sniper.png"

# command
$c = New-Canvas 48 48
TurretBase $c
$c.G.DrawLine((P 55 58 52 2), 24, 4, 24, 20)
$c.G.FillEllipse((B 235 235 230), 21, 2, 6, 6)
$c.G.FillEllipse((B 205 205 200), 17, 22, 14, 14)
Save-Canvas $c "icon_Turret_command.png"

# storm
$c = New-Canvas 48 48
TurretBase $c
$c.G.FillEllipse((B 205 205 200), 12, 19, 10, 10)
$c.G.FillEllipse((B 205 205 200), 26, 19, 10, 10)
$c.G.DrawEllipse((P 55 58 52 2), 12, 19, 10, 10)
$c.G.DrawEllipse((P 55 58 52 2), 26, 19, 10, 10)
Save-Canvas $c "icon_Turret_storm.png"

# ================= BARRELS (48x64, drawn in top half) =================

# standard
$c = New-Canvas 48 64
$c.G.FillRectangle((B 240 240 236), 20, 10, 8, 50)
$c.G.DrawRectangle((P 55 58 52 2), 20, 10, 8, 50)
Save-Canvas $c "icon_Barrel_standard.png"

# mg
$c = New-Canvas 48 64
$c.G.FillRectangle((B 240 240 236), 22, 14, 4, 46)
$c.G.DrawRectangle((P 55 58 52 2), 22, 14, 4, 46)
$c.G.FillRectangle((B 225 225 220), 16, 30, 16, 14)
$c.G.DrawRectangle((P 55 58 52 2), 16, 30, 16, 14)
Save-Canvas $c "icon_Barrel_mg.png"

# cannon
$c = New-Canvas 48 64
$c.G.FillRectangle((B 240 240 236), 17, 12, 14, 48)
$c.G.DrawRectangle((P 55 58 52 2), 17, 12, 14, 48)
$c.G.FillRectangle((B 240 240 236), 13, 6, 22, 12)
$c.G.DrawRectangle((P 55 58 52 2), 13, 6, 22, 12)
Save-Canvas $c "icon_Barrel_cannon.png"

# duplex
$c = New-Canvas 48 64
$c.G.FillRectangle((B 240 240 236), 17, 12, 6, 48)
$c.G.DrawRectangle((P 55 58 52 2), 17, 12, 6, 48)
$c.G.FillRectangle((B 240 240 236), 25, 12, 6, 48)
$c.G.DrawRectangle((P 55 58 52 2), 25, 12, 6, 48)
Save-Canvas $c "icon_Barrel_duplex.png"

# shotgun
$c = New-Canvas 48 64
$pts = New-Object System.Drawing.PointF[] 4
$pts[0] = [System.Drawing.PointF]::new(16, 16); $pts[1] = [System.Drawing.PointF]::new(32, 16)
$pts[2] = [System.Drawing.PointF]::new(36, 4);  $pts[3] = [System.Drawing.PointF]::new(12, 4)
$c.G.FillPolygon((B 240 240 236), $pts)
$c.G.DrawPolygon((P 55 58 52 2), $pts)
$c.G.FillRectangle((B 240 240 236), 18, 16, 12, 44)
$c.G.DrawRectangle((P 55 58 52 2), 18, 16, 12, 44)
Save-Canvas $c "icon_Barrel_shotgun.png"

# ap
$c = New-Canvas 48 64
$c.G.FillRectangle((B 240 240 236), 20, 12, 8, 48)
$c.G.DrawRectangle((P 55 58 52 2), 20, 12, 8, 48)
$fins = New-Object System.Drawing.PointF[] 3
$fins[0] = [System.Drawing.PointF]::new(20, 46); $fins[1] = [System.Drawing.PointF]::new(12, 60); $fins[2] = [System.Drawing.PointF]::new(20, 60)
$c.G.FillPolygon((B 225 225 220), $fins)
$fins[0] = [System.Drawing.PointF]::new(28, 46); $fins[1] = [System.Drawing.PointF]::new(36, 60); $fins[2] = [System.Drawing.PointF]::new(28, 60)
$c.G.FillPolygon((B 225 225 220), $fins)
Save-Canvas $c "icon_Barrel_ap.png"

# rail
$c = New-Canvas 48 64
$c.G.FillRectangle((B 240 240 236), 22, 12, 4, 48)
$c.G.FillRectangle((B 240 240 236), 15, 8, 4, 52)
$c.G.FillRectangle((B 240 240 236), 29, 8, 4, 52)
$c.G.DrawRectangle((P 55 58 52 2), 15, 8, 4, 52)
$c.G.DrawRectangle((P 55 58 52 2), 29, 8, 4, 52)
$c.G.FillRectangle((B 225 225 220), 14, 18, 20, 5)
$c.G.FillRectangle((B 225 225 220), 14, 36, 20, 5)
Save-Canvas $c "icon_Barrel_rail.png"

Write-Host "Done: $artDir"
