<#
.SYNOPSIS
  Lists zmanim whose Kosher.Zmanim documentation is new, changed or removed since their
  explanation in Assets\zman-info.json was written.

.DESCRIPTION
  Run it after updating the Kosher.Zmanim package. For each zman, zman-info-sources.txt keeps a
  fingerprint of the library documentation its explanation was written from. The script compares
  those with the documentation in the package version that ZmanimTray.csproj uses, and lists:
    New      - a zman with no explanation yet (the app shows no info icon for it)
    Changed  - the library documentation changed; check the explanation still matches
    Removed  - no longer in the library; delete its explanation
  Rewrite the listed explanations (English and Hebrew), then record them:
    .\check-zman-info.ps1 -Stamp GetAlos72Minutes, GetTzais72Minutes
  or, after reviewing everything:
    .\check-zman-info.ps1 -StampAll
  Exits with 1 when something needs attention.
#>
param([string[]]$Stamp, [switch]$StampAll)
$ErrorActionPreference = 'Stop'

$infoPath = Join-Path $PSScriptRoot 'Assets\zman-info.json'
$sourcesPath = Join-Path $PSScriptRoot 'zman-info-sources.txt'

# The library's XML documentation, from the NuGet cache (restored if missing).
$version = ([xml](Get-Content (Join-Path $PSScriptRoot 'ZmanimTray.csproj'))).Project.ItemGroup.PackageReference |
    Where-Object Include -eq 'Kosher.Zmanim' | Select-Object -ExpandProperty Version
$pkg = Join-Path $env:USERPROFILE ".nuget\packages\kosher.zmanim\$version"
if (-not (Test-Path $pkg)) { dotnet restore (Join-Path $PSScriptRoot 'ZmanimTray.csproj') | Out-Null }
$xmlPath = Get-ChildItem $pkg -Recurse -Filter Kosher.Zmanim.xml | Select-Object -First 1
if (-not $xmlPath) { throw "Kosher.Zmanim.xml not found in $pkg" }
$xml = [xml](Get-Content $xmlPath.FullName -Raw -Encoding UTF8)

# Parameterless Get* methods of the calendar classes, as listed in Settings (ZmanCatalog).
# shortcut: the XML has no return types, so the few that aren't zmanim are skipped by name; update this if the library adds more.
$notZmanim = '^Get(\w*KidushLevana|ShaahZmanis|TemporalHour|HashCode|AdjustedLocalDate|Midnight|Sunrise(BaalHatanya|BasedOnElevationSetting)$|Sunset(BaalHatanya|BasedOnElevationSetting)$)'
$sha = [Security.Cryptography.SHA256]::Create()
$current = @{}
foreach ($m in $xml.doc.members.member) {
    if ($m.name -notmatch '^M:Kosher\.Zmanim\.(ComprehensiveZmanimCalendar|ZmanimCalendar|AstronomicalCalendar)\.(Get\w+)$') { continue }
    $id = $Matches[2]
    if ($id -match $notZmanim -or $current.ContainsKey($id)) { continue }
    $text = ($m.OuterXml -replace '\s+', ' ').Trim()
    $current[$id] = -join ($sha.ComputeHash([Text.Encoding]::UTF8.GetBytes($text)) | ForEach-Object { $_.ToString('x2') })[0..15]
}

$info = (Get-Content $infoPath -Raw -Encoding UTF8 | ConvertFrom-Json).PSObject.Properties.Name
$sources = @{}
if (Test-Path $sourcesPath) {
    foreach ($line in Get-Content $sourcesPath) { $id, $hash = $line -split "`t"; if ($id) { $sources[$id] = $hash } }
}

if ($StampAll) { $Stamp = $info }
if ($Stamp) {
    foreach ($id in $Stamp) {
        if (-not $current.ContainsKey($id)) { throw "$id is not a zman in Kosher.Zmanim $version" }
        $sources[$id] = $current[$id]
    }
    $sources.Keys | Sort-Object | ForEach-Object { "$_`t$($sources[$_])" } | Set-Content $sourcesPath -Encoding UTF8
    Write-Host "Recorded $($Stamp.Count) explanation(s) as up to date with Kosher.Zmanim $version."
}

$new = $current.Keys | Where-Object { $_ -notin $info } | Sort-Object
$changed = $info | Where-Object { $current.ContainsKey($_) -and $sources[$_] -ne $current[$_] } | Sort-Object
$removed = $info | Where-Object { -not $current.ContainsKey($_) -and $_ -notlike "ZY*" } | Sort-Object

Write-Host "Kosher.Zmanim $version`: $($current.Count) zmanim, $($info.Count) explanations."
foreach ($g in @(@{ Name = 'New'; Ids = $new }, @{ Name = 'Changed'; Ids = $changed }, @{ Name = 'Removed'; Ids = $removed })) {
    if ($g.Ids) { Write-Host "$($g.Name):"; $g.Ids | ForEach-Object { Write-Host "  $_" } }
}
if ($new -or $changed -or $removed) { exit 1 }
Write-Host 'All explanations are up to date.'
exit 0
