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
        $r1 = $size * 0.34; $r2 = $size * 0.47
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

# --- MSIX logos (exact sizes; the sun is drawn smaller on tiles so it has some padding) ---
$assets = Join-Path $PSScriptRoot 'Assets'
New-Item -ItemType Directory -Force $assets | Out-Null
$logos = @(
    @{ Name = 'Square44x44Logo.png';   W = 44;  H = 44;  Scale = 1.0 },
    @{ Name = 'Square150x150Logo.png'; W = 150; H = 150; Scale = 0.6 },
    @{ Name = 'Wide310x150Logo.png';   W = 310; H = 150; Scale = 0.6 },
    @{ Name = 'StoreLogo.png';         W = 50;  H = 50;  Scale = 1.0 }
)
foreach ($l in $logos) {
    $bmp = New-SunBitmap $l.W $l.H $l.Scale
    $bmp.Save((Join-Path $assets $l.Name), [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
}
Write-Host "Icons written to Assets\app.ico and Packaging\Assets\"
