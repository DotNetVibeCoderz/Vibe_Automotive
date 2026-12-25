# Publishes a web application, starts it and requests a few paths. With -SetupCode it first creates an account and signs in.
param([Parameter(Mandatory)][string]$Project, [Parameter(Mandatory)][string]$Paths, [int]$Port = 5210, [string]$SetupCode)
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$root = Split-Path $PSScriptRoot
$out = Join-Path $root "artifacts/web/$Project"
# Static files of packages are only complete in published output.
dotnet publish (Join-Path $root "apps/$Project") -c Release -o $out --nologo -v q
if ($LASTEXITCODE -ne 0) { throw 'Publishing failed.' }
if ($SetupCode) { $env:Operations__SetupCode = $SetupCode }
$web = Start-Process dotnet -PassThru -WorkingDirectory $out -ArgumentList "$Project.dll --urls http://127.0.0.1:$Port"
try {
    $ready = $false
    for ($i = 0; -not $ready -and $i -lt 60; $i++) {
        if ($web.HasExited) { throw "The application stopped with exit code $($web.ExitCode)." }
        $client = New-Object Net.Sockets.TcpClient
        try { $client.Connect('127.0.0.1', $Port); $ready = $true } catch { Start-Sleep -Milliseconds 500 } finally { $client.Dispose() }
    }
    if (-not $ready) { throw 'The application did not start within 30 seconds.' }
    $session = New-Object Microsoft.PowerShell.Commands.WebRequestSession
    if ($SetupCode) {
        $first = ($Paths -split ',')[0]
        $closed = Invoke-WebRequest "http://127.0.0.1:$Port$first" -UseBasicParsing -TimeoutSec 60
        if ($closed.Content -notmatch 'href="/setup"') { throw "$first is open without signing in." }
        $setup = Invoke-WebRequest "http://127.0.0.1:$Port/setup" -UseBasicParsing -WebSession $session -TimeoutSec 60
        $token = [regex]::Match($setup.Content, 'name="__RequestVerificationToken" value="([^"]+)"').Groups[1].Value
        Invoke-WebRequest "http://127.0.0.1:$Port/account/setup" -UseBasicParsing -WebSession $session -TimeoutSec 60 -Method Post -Body @{
            __RequestVerificationToken = $token; code = $SetupCode; user = 'check'; name = 'Check'; password = [guid]::NewGuid().ToString() } | Out-Null
    }
    foreach ($path in $Paths -split ',') {
        $answer = Invoke-WebRequest "http://127.0.0.1:$Port$path" -UseBasicParsing -WebSession $session -TimeoutSec 60
        if ($SetupCode -and $answer.Content -notmatch 'action="/account/sign-out"') { throw "$path did not open after signing in." }
        "$path $($answer.StatusCode), $($answer.RawContentLength) bytes"
    }
} finally { if (-not $web.HasExited) { Stop-Process -Id $web.Id } }
