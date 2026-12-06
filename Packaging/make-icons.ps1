# Draws the sun icon and writes:
#   Assets\app.ico                    (exe and window icon: 16-256 px)
#   Packaging\Assets\*.png            (MSIX / Microsoft Store logos)
# Run from anywhere: powershell -File Packaging\make-icons.ps1
Add-Type -AssemblyName System.Drawing
$root = Split-Path $PSScriptRoot -Parent

function New-SunBitmap([int]$width, [int]$height, [double]$sunScale = 1.0) {
    $bmp = New-Object System.Drawing.Bitmap $width, $height
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.Clear([System.Drawing.Color]::Transparent)
    $size = [Math]::Min($width, $height) * $sunScale
    $cx = $width / 2.0; $cy = $height / 2.0
    $gold = [System.Drawing.Color]::FromArgb(255, 232, 163, 23)
    $deep = [System.Drawing.Color]::FromArgb(255, 201, 120, 18)
    $pen = New-Object System.Drawing.Pen $gold, ([Math]::Max(1.5, $size / 12.0))
    $pen.StartCap = 'Round'; $pen.EndCap = 'Round'
    for ($i = 0; $i -lt 8; $i++) {
        $a = $i * [Math]::PI / 4
        $r1 = $size * 0.33; $r2 = $size * 0.45   # 0.45 + half the pen width stays inside the bitmap
        $g.DrawLine($pen, [float]($cx + [Math]::Cos($a) * $r1), [float]($cy + [Math]::Sin($a) * $r1),
                          [float]($cx + [Math]::Cos($a) * $r2), [float]($cy + [Math]::Sin($a) * $r2))
    }
    $d = $size * 0.5
    $rect = New-Object System.Drawing.RectangleF ([float]($cx - $d / 2)), ([float]($cy - $d / 2)), ([float]$d), ([float]$d)
    $brush = New-Object System.Drawing.Drawing2D.LinearGradientBrush $rect, $gold, $deep, 45.0
    $g.FillEllipse($brush, $rect)
    $g.Dispose()
    return $bmp
}

function Get-PngBytes($bmp) {
    $ms = New-Object IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    return ,$ms.ToArray()
}

# --- app.ico (PNG-compressed entries) ---
$sizes = 16, 24, 32, 48, 64, 256
$pngs = foreach ($s in $sizes) { Get-PngBytes (New-SunBitmap $s $s) }
New-Item -ItemType Directory -Force (Join-Path $root 'Assets') | Out-Null
$fs = [IO.File]::Create((Join-Path $root 'Assets\app.ico')); $w = New-Object IO.BinaryWriter $fs
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $s = $sizes[$i]; $len = $pngs[$i].Length; $b = if ($s -ge 256) { 0 } else { $s }
    $w.Write([byte]$b); $w.Write([byte]$b); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$len); $w.Write([uint32]$offset); $offset += $len
}
foreach ($p in $pngs) { $w.Write($p) }
$w.Close()

# --- MSIX logos ---
# Each logo is written at every scale Windows asks for (scale-100 to scale-400), plus exact
# taskbar/Start sizes for the app icon (targetsize-*, plated and unplated). build.ps1 indexes
# them into resources.pri so Windows picks the sharpest one for the screen.
$assets = Join-Path $PSScriptRoot 'Assets'
if (Test-Path $assets) { Remove-Item $assets -Recurse -Force }
New-Item -ItemType Directory -Force $assets | Out-Null
function Save-Logo([string]$name, [int]$w, [int]$h, [double]$scale) {
    $bmp = New-SunBitmap $w $h $scale
    $bmp.Save((Join-Path $assets $name), [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
}
$scales = 100, 125, 150, 200, 400
$logos = @(
    @{ Name = 'Square44x44Logo';   W = 44;  H = 44;  Scale = 1.0 },
    @{ Name = 'Square71x71Logo';   W = 71;  H = 71;  Scale = 0.6 },
    @{ Name = 'Square150x150Logo'; W = 150; H = 150; Scale = 0.6 },
    @{ Name = 'Square310x310Logo'; W = 310; H = 310; Scale = 0.6 },
    @{ Name = 'Wide310x150Logo';   W = 310; H = 150; Scale = 0.6 },
    @{ Name = 'StoreLogo';         W = 50;  H = 50;  Scale = 1.0 }
)
foreach ($l in $logos) {
    foreach ($s in $scales) {
        $w = [int][Math]::Round($l.W * $s / 100.0); $h = [int][Math]::Round($l.H * $s / 100.0)
        Save-Logo "$($l.Name).scale-$s.png" $w $h $l.Scale
    }
}
foreach ($t in 16, 20, 24, 30, 32, 36, 40, 48, 60, 64, 72, 80, 96, 256) {
    Save-Logo "Square44x44Logo.targetsize-$t.png" $t $t 1.0
    Save-Logo "Square44x44Logo.targetsize-${t}_altform-unplated.png" $t $t 1.0
    Save-Logo "Square44x44Logo.targetsize-${t}_altform-lightunplated.png" $t $t 1.0
}

# --- Store listing art (Partner Center › Store listings › Store logos) ---
$art = Join-Path $root 'Store\logos'
New-Item -ItemType Directory -Force $art | Out-Null
$installed = (New-Object System.Drawing.Text.InstalledFontCollection).Families.Name
$display = if ($installed -contains 'Segoe UI Variable Display') { 'Segoe UI Variable Display' } else { 'Segoe UI' }
function New-Art([string]$file, [int]$w, [int]$h, [bool]$withName) {
    $bmp = New-Object System.Drawing.Bitmap $w, $h
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'; $g.InterpolationMode = 'HighQualityBicubic'; $g.TextRenderingHint = 'AntiAliasGridFit'
    $c1 = [System.Drawing.ColorTranslator]::FromHtml('#FDF7EC'); $c2 = [System.Drawing.ColorTranslator]::FromHtml('#F2DDB5')
    $bg = New-Object System.Drawing.Drawing2D.LinearGradientBrush (New-Object System.Drawing.Point 0, 0), (New-Object System.Drawing.Point $w, $h), $c1, $c2
    $bg.WrapMode = 'TileFlipXY'; $g.FillRectangle($bg, 0, 0, $w, $h)
    $side = [Math]::Min($w, $h)
    $cy = if ($withName) { $h * 0.42 } else { $h / 2.0 }
    foreach ($i in 0..5) {   # soft glow behind the sun
        $r = $side * (0.46 - $i * 0.05)
        $b = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb((8 + $i * 4), 232, 162, 58))
        $g.FillEllipse($b, [float]($w / 2.0 - $r), [float]($cy - $r), [float](2 * $r), [float](2 * $r))
    }
    $sunSize = [int]($side * 0.62)
    $sun = New-SunBitmap $sunSize $sunSize 1.0
    $g.DrawImage($sun, [int]($w / 2.0 - $sunSize / 2.0), [int]($cy - $sunSize / 2.0), $sunSize, $sunSize)
    $sun.Dispose()
    if ($withName) {
        $font = New-Object System.Drawing.Font $display, ([float]($w * 0.085)), ([System.Drawing.FontStyle]::Bold), ([System.Drawing.GraphicsUnit]::Pixel)
        $fmt = New-Object System.Drawing.StringFormat; $fmt.Alignment = 'Center'; $fmt.LineAlignment = 'Center'
        $brush = New-Object System.Drawing.SolidBrush ([System.Drawing.ColorTranslator]::FromHtml('#4A3420'))
        $g.DrawString("Zmanim Tray Widget", $font, $brush, (New-Object System.Drawing.RectangleF 0, ([float]($h * 0.74)), $w, ([float]($h * 0.12))), $fmt)
    }
    $g.Dispose()
    $bmp.Save((Join-Path $art $file), [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
}
New-Art 'boxart-1x1-2160.png' 2160 2160 $false
New-Art 'poster-2x3-1440x2160.png' 1440 2160 $true
New-Art 'tile-1x1-300.png' 300 300 $false
Write-Host "Icons written to Assets\app.ico, Packaging\Assets\ and Store\logos\"
