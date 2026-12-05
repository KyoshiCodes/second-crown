<#
  export-windows.ps1 — OPTIONAL helper. Builds the early-access Windows download of the Godot shell.

  It does exactly what Project -> Export -> "Windows Early Access" -> Export Project does in the editor:
    1. dotnet build godot/shell/SecondCrownShell.csproj   (catches C# errors early)
    2. Godot --headless --export-release "Windows Early Access"
    3. Checks the payload and Windows file details, then writes godot/shell/build/SecondCrownShell-windows.zip

  Needs: Godot 4.7.2 .NET, the .NET 8 SDK, and the Godot 4.7.2 .NET export templates
  (Editor -> Manage Export Templates -> Download and Install). See godot/shell/README.md -> "Early-access Windows build".

  Run it from the repo folder (PowerShell):
    powershell -ExecutionPolicy Bypass -File godot/shell/export-windows.ps1 -Godot "C:\path\to\Godot_v4.7.2-stable_mono_win64_console.exe"

  Or set $env:GODOT once in the window and leave -Godot off.
  Output: godot/shell/build/windows/  (SecondCrownShell.exe, SecondCrownShell.pck, data_SecondCrownShell_windows_x86_64/)
  The build/ folder is git-ignored. Never commit the .exe.
#>
param(
  # Full path to the Godot 4.7.2 .NET *console* exe. Falls back to $env:GODOT.
  [string]$Godot = $env:GODOT
)

$ErrorActionPreference = "Stop"
$Preset = "Windows Early Access"           # must match name= in export_presets.cfg
$Shell  = $PSScriptRoot                    # godot/shell
$BuildDir = Join-Path $Shell "build"
$OutDir = Join-Path $BuildDir "windows"
$Exe    = Join-Path $OutDir "SecondCrownShell.exe"
$Zip    = Join-Path $BuildDir "SecondCrownShell-windows.zip"

if (-not $Godot -or -not (Test-Path -LiteralPath $Godot -PathType Leaf)) {
  Write-Host "Godot not found. Pass -Godot 'C:\path\to\Godot_v4.7.2-stable_mono_win64_console.exe' or set `$env:GODOT." -ForegroundColor Red
  exit 1
}

Write-Host "1/3 Building C# ..." -ForegroundColor Cyan
dotnet build (Join-Path $Shell "SecondCrownShell.csproj")
if ($LASTEXITCODE -ne 0) { Write-Host "C# build failed. Fix the errors above first." -ForegroundColor Red; exit 1 }

# Start from an empty folder so files from an older export never sneak into the zip.
foreach ($Path in @($BuildDir, $OutDir)) {
  if (Test-Path -LiteralPath $Path) {
    $Folder = Get-Item -LiteralPath $Path -Force
    if (!$Folder.PSIsContainer -or $Folder.FullName -ne $Path -or ($Folder.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
      throw "Expected a regular build folder at $Path."
    }
  }
}
if (Test-Path -LiteralPath $OutDir) { Remove-Item -LiteralPath $OutDir -Recurse -Force }
New-Item -ItemType Directory -Force $OutDir | Out-Null

$PresetPath = Join-Path $Shell "export_presets.cfg"
$PresetOriginal = [IO.File]::ReadAllText($PresetPath)
$PresetPatched = $false
if ($PresetOriginal -match '(?m)^application/icon="res://([^"]+)"') {
  $IconRel = $Matches[1]
  $IconPath = Join-Path $Shell ($IconRel -replace '/', '\')
  if (-not (Test-Path -LiteralPath $IconPath -PathType Leaf)) {
    Write-Host "Warning: app icon ($IconRel) is missing; exporting with Godot's default icon fallback." -ForegroundColor Yellow
    $PresetUpdated = $PresetOriginal -replace '(?m)^application/icon="res://[^"]+"', 'application/icon=""'
    [IO.File]::WriteAllText($PresetPath, $PresetUpdated, [Text.UTF8Encoding]::new($false))
    $PresetPatched = $true
  }
}

Write-Host "2/3 Exporting preset '$Preset' ..." -ForegroundColor Cyan
try {
  & $Godot --headless --path $Shell --export-release $Preset $Exe
  if ($LASTEXITCODE -ne 0) { throw "Godot export failed. See the errors above." }
} finally {
  if ($PresetPatched) {
    [IO.File]::WriteAllText($PresetPath, $PresetOriginal, [Text.UTF8Encoding]::new($false))
  }
}
# Godot can return 0 even when the export fails (e.g. missing templates), so verify every required output.
$Pck = Join-Path $OutDir "SecondCrownShell.pck"
$Data = Join-Path $OutDir "data_SecondCrownShell_windows_x86_64"
$Missing = @($Exe, $Pck, (Join-Path $Data "SecondCrownShell.dll"), (Join-Path $Data "coreclr.dll")) |
  Where-Object { -not (Test-Path -LiteralPath $_ -PathType Leaf) -or (Get-Item -LiteralPath $_).Length -eq 0 }
if ($Missing.Count -gt 0) {
  Write-Host "Export failed (missing: $($Missing -join ', ')). Most common cause: export templates not installed (Editor -> Manage Export Templates)." -ForegroundColor Red
  exit 1
}
$Payload = @($Exe, $Pck, $Data)
$Unexpected = Get-ChildItem -LiteralPath $OutDir -Force | Where-Object { $_.FullName -notin $Payload }
if ($Unexpected) { throw "Unexpected files in the Windows export: $($Unexpected.Name -join ', ')." }

$Version = (Get-Item -LiteralPath $Exe).VersionInfo
$Details = @{
  product_name = $Version.ProductName
  file_description = $Version.FileDescription
  file_version = $Version.FileVersion
  product_version = $Version.ProductVersion
  company_name = $Version.CompanyName
  copyright = $Version.LegalCopyright
}
$Settings = Get-Content -LiteralPath (Join-Path $Shell "export_presets.cfg")
foreach ($Field in $Details.Keys) {
  $Value = $Details[$Field]
  if (!$Value -or $Settings -cnotcontains ('application/{0}="{1}"' -f $Field, $Value)) {
    throw "The .exe's Windows file details differ from the export preset for application/$Field."
  }
}

Write-Host "3/3 Zipping ..." -ForegroundColor Cyan
Compress-Archive -LiteralPath $Payload -DestinationPath $Zip -Force

Write-Host "Done." -ForegroundColor Green
Write-Host "  Product: $($Version.ProductName) $($Version.ProductVersion) ($($Version.CompanyName))"
Write-Host "  Folder: $OutDir"
Write-Host "  Zip:    $Zip   (upload this; see docs/early-access.md)"
