param(
    [string]$UnityPath = "C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe",
    [string]$ProjectPath = "$PSScriptRoot\..\..\UnityProject"
)

$ErrorActionPreference = "Stop"
$LogPath = Join-Path $ProjectPath "Builds\build_windows_dx12.log"
New-Item -ItemType Directory -Force -Path (Split-Path $LogPath) | Out-Null

Write-Host "[KanoAyu WGMT] Starting Windows x64 + DirectX 12 build..." -ForegroundColor Cyan
& $UnityPath -batchmode -quit `
    -projectPath $ProjectPath `
    -buildTarget Win64 `
    -executeMethod KanoAyuWGMT.Editor.ProjectSetupBuilder.BuildWindowsDX12 `
    -logFile $LogPath

if ($LASTEXITCODE -ne 0) {
    Write-Host "Build failed! Check log: $LogPath" -ForegroundColor Red
    exit $LASTEXITCODE
}

Write-Host "Windows DirectX 12 build succeeded!" -ForegroundColor Green
