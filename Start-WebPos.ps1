param(
    [switch]$NoBrowser
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$apiUrl = 'http://localhost:5014'
$clientUrl = 'https://localhost:5173'

function Test-Url([string]$Url) {
    & curl.exe --insecure --silent --fail --max-time 2 --output NUL $Url
    return $LASTEXITCODE -eq 0
}

Write-Host 'API kontrol ediliyor...'
if (-not (Test-Url "$apiUrl/health/ready")) {
    Write-Host 'API baslatiliyor...'
    Start-Process dotnet `
        -ArgumentList @('run', '--project', 'WebPos.Api', '--urls', 'http://0.0.0.0:5014') `
        -WorkingDirectory $root `
        -WindowStyle Hidden `
        -RedirectStandardOutput (Join-Path $root 'work-api-run.log') `
        -RedirectStandardError (Join-Path $root 'work-api-run.err.log')
}

$apiReady = $false
for ($attempt = 0; $attempt -lt 60; $attempt++) {
    if (Test-Url "$apiUrl/health/ready") {
        $apiReady = $true
        break
    }
    Start-Sleep -Milliseconds 500
}
if (-not $apiReady) {
    throw "WebPos API başlatılamadı. work-api-run.err.log dosyasını kontrol edin."
}

Write-Host 'Arayuz kontrol ediliyor...'
if (-not (Test-Url $clientUrl)) {
    Write-Host 'Arayuz baslatiliyor...'
    Start-Process npm.cmd `
        -ArgumentList @('run', 'dev', '--', '--host', '0.0.0.0') `
        -WorkingDirectory (Join-Path $root 'webpos-client') `
        -WindowStyle Hidden `
        -RedirectStandardOutput (Join-Path $root 'work-vite-dev.log') `
        -RedirectStandardError (Join-Path $root 'work-vite-dev.err.log')
}

$clientReady = $false
for ($attempt = 0; $attempt -lt 40; $attempt++) {
    if (Test-Url $clientUrl) {
        $clientReady = $true
        break
    }
    Start-Sleep -Milliseconds 500
}
if (-not $clientReady) {
    throw "WebPos arayüzü başlatılamadı. work-vite-dev.err.log dosyasını kontrol edin."
}

Write-Host "WebPos hazır: $clientUrl" -ForegroundColor Green
Write-Host "API durumu: $apiUrl/health/ready"

if (-not $NoBrowser) {
    Start-Process $clientUrl
}
