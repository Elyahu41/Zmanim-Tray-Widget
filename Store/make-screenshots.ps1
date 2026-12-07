<#
.SYNOPSIS
  Makes the Microsoft Store screenshots (1920x1080 PNG) in Store\screenshots\.

.DESCRIPTION
  Builds the app, renders the popup and settings with the app's own --snapshot mode
  (light, dark and Hebrew), and places each on a warm background with a caption.
  The times shown are for Lakewood, NJ at the moment you run it, so run it in the daytime.
  Pass -Location "Name|lat|lon|elevation|time zone" to use another city (where it is daytime now).
#>
param([string]$Location)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$root = Split-Path $PSScriptRoot -Parent
$exeDir = Join-Path $root 'obj\snap-publish'
$raw = Join-Path $root 'obj\snapshots'
$outDir = Join-Path $PSScriptRoot 'screenshots'

# ---- 1. Render the app ----
Write-Host "Building..."
dotnet publish (Join-Path $root 'ZmanimTray.csproj') -c Release -r win-x64 --self-contained -nologo -v q `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o $exeDir | Out-Null
if ($LASTEXITCODE) { throw "dotnet publish failed" }

Remove-Item $raw -Recurse -Force -ErrorAction SilentlyContinue
foreach ($flags in @('', '--dark', '--he')) {
    $locArg = if ($Location) { "--location `"$Location`"" } else { '' }
    $p = Start-Process (Join-Path $exeDir 'Zmanim.exe') -ArgumentList "--snapshot `"$raw`" $flags $locArg" -PassThru -Wait
    if ($p.ExitCode) { throw "snapshot $flags failed" }
}

# ---- 2. Compose ----
$W = 1920; $H = 1080
$installed = (New-Object System.Drawing.Text.InstalledFontCollection).Families.Name
$display = if ($installed -contains 'Segoe UI Variable Display') { 'Segoe UI Variable Display' } else { 'Segoe UI' }
$text = if ($installed -contains 'Segoe UI Variable Text') { 'Segoe UI Variable Text' } else { 'Segoe UI' }

function Color([string]$hex, [int]$a = 255) {
    $c = [System.Drawing.ColorTranslator]::FromHtml($hex)
    [System.Drawing.Color]::FromArgb($a, $c.R, $c.G, $c.B)
}

function RoundedPath([System.Drawing.RectangleF]$r, [float]$rad) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $rad * 2
    $p.AddArc($r.X, $r.Y, $d, $d, 180, 90)
    $p.AddArc($r.Right - $d, $r.Y, $d, $d, 270, 90)
    $p.AddArc($r.Right - $d, $r.Bottom - $d, $d, $d, 0, 90)
    $p.AddArc($r.X, $r.Bottom - $d, $d, $d, 90, 90)
    $p.CloseFigure()
    $p
}

function New-Shot {
    param([string]$Name, [string]$Image, [string]$Label, [string]$Title, [string]$Subtitle,
          [switch]$Dark, [switch]$Window, [switch]$ImageLeft)

    $bmp = New-Object System.Drawing.Bitmap $W, $H
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'; $g.InterpolationMode = 'HighQualityBicubic'
    $g.TextRenderingHint = 'AntiAliasGridFit'; $g.PixelOffsetMode = 'HighQuality'

    # Background: warm gradient with a soft sun in the corner (never blue).
    $c1 = if ($Dark) { Color '#2E261D' } else { Color '#FDF7EC' }
    $c2 = if ($Dark) { Color '#16120E' } else { Color '#F2DDB5' }
    $bg = New-Object System.Drawing.Drawing2D.LinearGradientBrush (New-Object System.Drawing.Point 0, 0), (New-Object System.Drawing.Point $W, $H), $c1, $c2
    $g.FillRectangle($bg, 0, 0, $W, $H)
    $sunX = if ($ImageLeft) { -260 } else { $W - 560 }
    foreach ($i in 0..5) {
        $r = 420 - $i * 50
        $b = New-Object System.Drawing.SolidBrush (Color '#E8A23A' (10 + $i * 4))
        $g.FillEllipse($b, $sunX + 400 - $r, -380 + 400 - $r, $r * 2, $r * 2)
    }

    # Picture, fitted into its half.
    $img = [System.Drawing.Image]::FromFile((Join-Path $raw $Image))
    $boxX = if ($ImageLeft) { 90 } else { 960 }
    $box = New-Object System.Drawing.RectangleF $boxX, 70, 870, ($H - 140)
    $scale = [Math]::Min(1.0, [Math]::Min($box.Width / $img.Width, $box.Height / $img.Height))
    $iw = $img.Width * $scale; $ih = $img.Height * $scale
    $dest = New-Object System.Drawing.RectangleF ($box.X + ($box.Width - $iw) / 2), ($box.Y + ($box.Height - $ih) / 2), $iw, $ih

    if ($Window) {
        # The settings picture has square corners and no shadow: add both, like a Windows 11 window.
        foreach ($i in 1..14) {
            $sr = New-Object System.Drawing.RectangleF ($dest.X - $i), ($dest.Y - $i + 10), ($dest.Width + 2 * $i), ($dest.Height + 2 * $i)
            $sp = RoundedPath $sr (14 + $i)
            $g.FillPath((New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(6, 0, 0, 0))), $sp)
        }
        $path = RoundedPath $dest 14
        $g.SetClip($path)
        $g.DrawImage($img, $dest)
        $g.ResetClip()
        $edge = if ($Dark) { Color '#4A3F33' } else { Color '#E2D3BC' }
        $g.DrawPath((New-Object System.Drawing.Pen $edge, 1.5), $path)
    } else {
        $g.DrawImage($img, $dest) # the popup already has rounded corners and a shadow
    }
    $img.Dispose()

    # Caption on the other half.
    $tx = if ($ImageLeft) { 1040 } else { 130 }
    $tw = 760
    $titleColor = if ($Dark) { Color '#F6EBDA' } else { Color '#3A2914' }
    $subColor = if ($Dark) { Color '#CDBA9C' } else { Color '#6B5435' }
    $accent = if ($Dark) { Color '#E3A645' } else { Color '#B7701A' }

    $fLabel = New-Object System.Drawing.Font $text, 22, ([System.Drawing.FontStyle]::Bold), ([System.Drawing.GraphicsUnit]::Pixel)
    $fTitle = New-Object System.Drawing.Font $display, 60, ([System.Drawing.FontStyle]::Bold), ([System.Drawing.GraphicsUnit]::Pixel)
    $fSub = New-Object System.Drawing.Font $text, 30, ([System.Drawing.FontStyle]::Regular), ([System.Drawing.GraphicsUnit]::Pixel)
    $fmt = New-Object System.Drawing.StringFormat

    $titleSize = $g.MeasureString($Title, $fTitle, $tw, $fmt)
    $subSize = $g.MeasureString($Subtitle, $fSub, $tw, $fmt)
    $total = 34 + 18 + $titleSize.Height + 26 + $subSize.Height
    $y = ($H - $total) / 2

    $g.DrawString($Label.ToUpperInvariant(), $fLabel, (New-Object System.Drawing.SolidBrush $accent), $tx, $y)
    $y += 34 + 18
    $g.DrawString($Title, $fTitle, (New-Object System.Drawing.SolidBrush $titleColor), (New-Object System.Drawing.RectangleF $tx, $y, $tw, ($titleSize.Height + 10)), $fmt)
    $y += $titleSize.Height + 26
    $g.DrawString($Subtitle, $fSub, (New-Object System.Drawing.SolidBrush $subColor), (New-Object System.Drawing.RectangleF $tx, $y, $tw, ($subSize.Height + 10)), $fmt)

    $g.Dispose()
    New-Item -ItemType Directory -Force $outDir | Out-Null
    $bmp.Save((Join-Path $outDir $Name), [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    Write-Host "  $Name"
}

Write-Host "Composing..."
New-Shot -Name '1-popup.png' -Image 'popup.png' -Label 'Zmanim' `
    -Title "Today's zmanim, one click away" `
    -Subtitle 'Lives in the notification area. Click the sun to see the day''s zmanim, the next one coming up, the Hebrew date and, if you like, the Daf Yomi.'
New-Shot -Name '2-choose-zmanim.png' -Image 'settings-zmanim.png' -Window -ImageLeft -Label 'Your list' `
    -Title 'Your zmanim, from a list of 170+' `
    -Subtitle 'Choose which zmanim to show from every zman in the comprehensive zmanim calendar: Alos, Misheyakir, Sof Zman Shma MG"A and GR"A, Plag, Tzais and many more.'
New-Shot -Name '3-reminders.png' -Image 'settings-reminders.png' -Window -Label 'Reminders' `
    -Title 'A reminder before any zman' `
    -Subtitle 'Tap the bell next to a zman and choose how many minutes before. A Windows notification lets you know.'
New-Shot -Name '4-location.png' -Image 'settings-location.png' -Window -ImageLeft -Label 'Location' `
    -Title 'Where you are, or any city' `
    -Subtitle 'Use this device''s location, updated every 30 minutes, or search for a city, or enter exact coordinates and elevation.'
New-Shot -Name '5-dark.png' -Image 'popup-dark.png' -Dark -Label 'Light and dark' `
    -Title 'Matches your Windows theme' `
    -Subtitle 'Warm light and dark themes that follow Windows, or pick the one you like.'
New-Shot -Name '6-hebrew.png' -Image 'popup-he.png' -ImageLeft -Label 'עברית' `
    -Title 'Fully in Hebrew too' `
    -Subtitle 'When Windows is in Hebrew, the whole app is in Hebrew and right to left, including every zman name.'

Remove-Item $exeDir, $raw -Recurse -Force -ErrorAction SilentlyContinue
Write-Host "Done: $outDir"
