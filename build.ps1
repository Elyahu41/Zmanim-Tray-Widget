<#
.SYNOPSIS
  Builds both release outputs into dist\:
    Zmanim-<version>.exe           one self-contained exe to send to people (no install, no .NET needed)
    Zmanim_<version>_x64.msix      the package to upload to the Microsoft Store

.DESCRIPTION
  The MSIX is unsigned. That is what Partner Center expects: the Store signs it after certification.
  The defaults below are the values from Partner Center › Product management › Product identity
  for the reserved name "Zmanim Tray Widget".

.EXAMPLE
  .\build.ps1
.EXAMPLE
  .\build.ps1 -IdentityName "12345Elyahu41.Zmanim" -Publisher "CN=ABCDEF12-3456-7890-ABCD-EF1234567890" -PublisherDisplayName "Elyahu41"
#>
param(
    # Package/Identity/Name from Partner Center
    [string]$IdentityName = "ElyahuJacobi.ZmanimTrayWidget",
    # Package/Identity/Publisher from Partner Center (looks like CN=XXXXXXXX-XXXX-...)
    [string]$Publisher = "CN=BD4AEEA6-05E4-4E81-AB8E-630062B10ED7",
    # Package/Properties/PublisherDisplayName from Partner Center
    [string]$PublisherDisplayName = "Elyahu Jacobi",
    # The reserved app name
    [string]$DisplayName = "Zmanim Tray Widget",
    # Defaults to <Version> in ZmanimTray.csproj
    [string]$Version
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$proj = Join-Path $root 'ZmanimTray.csproj'
$dist = Join-Path $root 'dist'
$layout = Join-Path $root 'obj\msix-layout'

if (-not $Version) {
    $Version = ([xml](Get-Content $proj)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
}
if ($Version -notmatch '^\d+\.\d+\.\d+$') { throw "Version must look like 1.2.3 (got '$Version')" }
$msixVersion = "$Version.0"   # the Store requires the fourth number to be 0

New-Item -ItemType Directory -Force $dist | Out-Null
$common = @('-c', 'Release', '-r', 'win-x64', '--self-contained', "-p:Version=$Version", '-nologo')

# ---- 1. Single-file exe ----
Write-Host "Building Zmanim-$Version.exe..." -ForegroundColor Cyan
$exeOut = Join-Path $root 'obj\exe-publish'
if (Test-Path $exeOut) { Remove-Item $exeOut -Recurse -Force }
dotnet publish $proj @common -o $exeOut -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
if ($LASTEXITCODE) { throw "dotnet publish (exe) failed" }
Copy-Item (Join-Path $exeOut 'Zmanim.exe') (Join-Path $dist "Zmanim-$Version.exe") -Force

# ---- 2. MSIX ----
Write-Host "Building Zmanim_${Version}_x64.msix..." -ForegroundColor Cyan
if (Test-Path $layout) { Remove-Item $layout -Recurse -Force }
dotnet publish $proj @common -o $layout
if ($LASTEXITCODE) { throw "dotnet publish (msix layout) failed" }
Get-ChildItem $layout -Filter *.pdb | Remove-Item

$manifest = Get-Content (Join-Path $root 'Packaging\AppxManifest.xml') -Raw
$manifest = $manifest.Replace('$IdentityName$', $IdentityName).Replace('$Publisher$', [Security.SecurityElement]::Escape($Publisher)).
    Replace('$PublisherDisplayName$', [Security.SecurityElement]::Escape($PublisherDisplayName)).
    Replace('$DisplayName$', [Security.SecurityElement]::Escape($DisplayName)).Replace('$Version$', $msixVersion)
[IO.File]::WriteAllText((Join-Path $layout 'AppxManifest.xml'), $manifest, (New-Object Text.UTF8Encoding $false))
Copy-Item (Join-Path $root 'Packaging\Assets') (Join-Path $layout 'Assets') -Recurse -Force

$makeappx = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\*\x64\makeappx.exe" -ErrorAction SilentlyContinue |
    Sort-Object FullName -Descending | Select-Object -First 1
if (-not $makeappx) { throw "makeappx.exe not found. Install the Windows SDK (it comes with Visual Studio's 'Windows application development' workload)." }

# Index the scaled logos (Assets\*.scale-200.png etc.) so Windows can find them by their plain names.
$makepri = Join-Path $makeappx.DirectoryName 'makepri.exe'
$priConfig = Join-Path $root 'obj\priconfig.xml'
& $makepri createconfig /cf $priConfig /dq en-US_he-IL /pv 10.0.0 /o | Out-Null
if ($LASTEXITCODE) { throw "makepri createconfig failed" }
# Only the logos are indexed: .NET's satellite folders (de\, tr\, ...) would be read as language folders.
$priRoot = Join-Path $root 'obj\pri-root'
if (Test-Path $priRoot) { Remove-Item $priRoot -Recurse -Force }
New-Item -ItemType Directory $priRoot | Out-Null
Copy-Item (Join-Path $root 'Packaging\Assets') (Join-Path $priRoot 'Assets') -Recurse
Copy-Item (Join-Path $layout 'AppxManifest.xml') $priRoot
& $makepri new /pr $priRoot /cf $priConfig /mn (Join-Path $priRoot 'AppxManifest.xml') /of (Join-Path $layout 'resources.pri') /o | Out-Null
if ($LASTEXITCODE) { throw "makepri new failed" }

$msix = Join-Path $dist "Zmanim_${Version}_x64.msix"
& $makeappx.FullName pack /d $layout /p $msix /o
if ($LASTEXITCODE) { throw "makeappx failed" }

Write-Host ""
Write-Host "Done:" -ForegroundColor Green
Get-ChildItem $dist | Where-Object { $_.Name -like "*$Version*" } | ForEach-Object { "  {0}  ({1:N0} MB)" -f $_.FullName, ($_.Length / 1MB) }
