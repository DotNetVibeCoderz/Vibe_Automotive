# Installs the packed templates and tool in a temporary folder, builds every template and runs two of the results.
# Automotive.Net packages come from artifacts/packages, everything else from nuget.org.
$ErrorActionPreference = 'Stop'
$packages = Resolve-Path "$PSScriptRoot/../artifacts/packages"
$work = Join-Path ([IO.Path]::GetTempPath()) "automotive-net-verify-$([guid]::NewGuid().ToString('N').Substring(0, 8))"
New-Item -ItemType Directory $work | Out-Null
function Assert-Success([string]$step) { if ($LASTEXITCODE -ne 0) { throw "$step failed with exit code $LASTEXITCODE." } }
Push-Location $work
try {
    # A separate package folder, so that an older build of the same version in the user cache is not used.
    @"
<configuration>
  <config><add key="globalPackagesFolder" value="$work/packages" /></config>
  <packageSources><clear /><add key="nuget.org" value="https://api.nuget.org/v3/index.json" /><add key="packed" value="$packages" /></packageSources>
  <packageSourceMapping>
    <packageSource key="nuget.org"><package pattern="*" /></packageSource>
    <packageSource key="packed"><package pattern="Gravicode.Automotive.Net" /><package pattern="Gravicode.Automotive.Net.*" /></packageSource>
  </packageSourceMapping>
</configuration>
"@ | Set-Content nuget.config
    $templates = (Get-ChildItem $packages -Filter 'Gravicode.Automotive.Net.Templates.*.nupkg').FullName
    dotnet new install $templates --debug:custom-hive "$work/hive" | Out-Null; Assert-Success 'Template installation'
    foreach ($kind in 'console', 'api', 'blazor', 'avalonia') {
        dotnet new "automotive-$kind" -n "Try$kind" --debug:custom-hive "$work/hive" | Out-Null; Assert-Success "Template $kind"
        dotnet build "Try$kind" -v q -warnaserror; Assert-Success "Build of $kind"
    }
    Push-Location Tryconsole; $text = dotnet run --no-build | Out-String; Assert-Success 'Console template'; Pop-Location
    if ($text -notmatch 'P0301') { throw 'The console template did not find the simulated fault.' }
    dotnet tool install Gravicode.Automotive.Net.Cli --tool-path "$work/tool" --configfile nuget.config --prerelease; Assert-Success 'Tool installation'
    & "$work/tool/automotive" run lane-change; Assert-Success 'Command line tool'
    Write-Output 'All packages work from a new project.'
}
finally { Pop-Location; Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue }
