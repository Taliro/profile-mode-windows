param(
    [string]$Configuration = "Release",
    [string]$Runtime = "win-x64"
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$project = Join-Path $root "profile-mode-windows\profile-mode-windows.csproj"
$publishDirectory = Join-Path $root "artifacts\publish"
$installerScript = Join-Path $root "installer\ProfileMode.iss"

Write-Host "Publication de Profile Mode..." -ForegroundColor Cyan
dotnet publish $project `
    --configuration $Configuration `
    --runtime $Runtime `
    --self-contained true `
    --output $publishDirectory `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:DebugType=None `
    -p:DebugSymbols=false

if ($LASTEXITCODE -ne 0) {
    throw "La publication de l'application a échoué."
}

$isccCandidates = @(
    (Join-Path ${env:ProgramFiles(x86)} "Inno Setup 6\ISCC.exe"),
    (Join-Path $env:ProgramFiles "Inno Setup 6\ISCC.exe")
)

$iscc = $isccCandidates | Where-Object { $_ -and (Test-Path $_) } | Select-Object -First 1
if (-not $iscc) {
    $command = Get-Command "ISCC.exe" -ErrorAction SilentlyContinue
    if ($command) {
        $iscc = $command.Source
    }
}

if (-not $iscc) {
    throw "Inno Setup 6 est requis. Installez-le depuis https://jrsoftware.org/isdl.php puis relancez ce script."
}

Write-Host "Création de l'installateur..." -ForegroundColor Cyan
& $iscc $installerScript

if ($LASTEXITCODE -ne 0) {
    throw "La création de l'installateur a échoué."
}

$output = Join-Path $root "artifacts\installer"
Write-Host "Installateur créé dans : $output" -ForegroundColor Green
