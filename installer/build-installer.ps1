<#
.SYNOPSIS
    Builds a self-contained Windows x64 release of Ibc716Utility (.NET 10)
    and compiles the Inno Setup installer (.exe).
#>
[CmdletBinding()]
param(
    [string]$Runtime = "win-x64",
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"
$RepoRoot = Split-Path -Parent $PSScriptRoot
$ProjectFile = Join-Path $RepoRoot "Ibc716Utility.Desktop\Ibc716Utility.Desktop.csproj"
$PublishDir = Join-Path $RepoRoot "publish\$Runtime"
$IssFile = Join-Path $PSScriptRoot "Ibc716Utility.iss"

Write-Host "=== 1. Publishing self-contained $Runtime build ===" -ForegroundColor Cyan
if (Test-Path $PublishDir) {
    Remove-Item -Recurse -Force $PublishDir
}

dotnet publish $ProjectFile `
    -c $Configuration `
    -r $Runtime `
    --self-contained true `
    -p:PublishSingleFile=false `
    -p:PublishReadyToRun=true `
    -o $PublishDir

if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE"
}

Write-Host "=== 2. Locating Inno Setup Compiler (ISCC.exe) ===" -ForegroundColor Cyan
$IsccCandidates = @(
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
    "${env:ProgramFiles}\Inno Setup 6\ISCC.exe",
    "${env:LOCALAPPDATA}\Programs\Inno Setup 6\ISCC.exe"
)
$Iscc = $IsccCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1

if (-not $Iscc) {
    $cmd = Get-Command iscc -ErrorAction SilentlyContinue
    if ($cmd) { $Iscc = $cmd.Source }
}

if (-not $Iscc) {
    Write-Warning "Inno Setup 6 (ISCC.exe) was not found."
    Write-Host "Install it via winget:  winget install JRSoftware.InnoSetup" -ForegroundColor Yellow
    Write-Host "Then re-run:            .\installer\build-installer.ps1" -ForegroundColor Yellow
    exit 1
}

Write-Host "=== 3. Compiling installer with $Iscc ===" -ForegroundColor Cyan
& $Iscc $IssFile
if ($LASTEXITCODE -ne 0) {
    throw "ISCC failed with exit code $LASTEXITCODE"
}

$OutDir = Join-Path $PSScriptRoot "output"
Write-Host ""
Write-Host "Installer built successfully!" -ForegroundColor Green
Get-ChildItem $OutDir -Filter "*.exe" | ForEach-Object {
    Write-Host "  -> $($_.FullName) ($([math]::Round($_.Length / 1MB, 1)) MB)" -ForegroundColor Green
}
