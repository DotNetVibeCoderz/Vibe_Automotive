# Publishes a web application, starts it and requests a few paths.
param([Parameter(Mandatory)][string]$Project, [Parameter(Mandatory)][string]$Paths, [int]$Port = 5210)
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$root = Split-Path $PSScriptRoot
$out = Join-Path $root "artifacts/web/$Project"
# Static files of packages are only complete in published output.
dotnet publish (Join-Path $root "apps/$Project") -c Release -o $out --nologo -v q
if ($LASTEXITCODE -ne 0) { throw 'Publishing failed.' }
$web = Start-Process dotnet -PassThru -WorkingDirectory $out -ArgumentList "$Project.dll --urls http://127.0.0.1:$Port"
try {
    $ready = $false
    for ($i = 0; -not $ready -and $i -lt 60; $i++) {
        if ($web.HasExited) { throw "The application stopped with exit code $($web.ExitCode)." }
        $client = New-Object Net.Sockets.TcpClient
        try { $client.Connect('127.0.0.1', $Port); $ready = $true } catch { Start-Sleep -Milliseconds 500 } finally { $client.Dispose() }
    }
    if (-not $ready) { throw 'The application did not start within 30 seconds.' }
    foreach ($path in $Paths -split ',') {
        $answer = Invoke-WebRequest "http://127.0.0.1:$Port$path" -UseBasicParsing -TimeoutSec 60
        "$path $($answer.StatusCode), $($answer.RawContentLength) bytes"
    }
} finally { if (-not $web.HasExited) { Stop-Process -Id $web.Id } }
