# Packs all packages into artifacts/packages. The version is VersionPrefix in Directory.Build.props.
param([string]$ExpectedTag = '')
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$version = ([xml](Get-Content Directory.Build.props -Raw)).SelectSingleNode('//VersionPrefix').InnerText
if ($ExpectedTag -and $ExpectedTag -ne "automotive-net-v$version") { throw "Release tag $ExpectedTag does not match version $version in Directory.Build.props." }
# New projects must reference the version that is released with the templates.
foreach ($file in Get-ChildItem templates -Recurse -Force -Filter template.json) {
    if ((Get-Content $file.FullName -Raw | ConvertFrom-Json).symbols.AutomotiveVersion.defaultValue -ne $version) { throw "$($file.FullName) does not use version $version." }
}
if (Test-Path artifacts/packages) { Remove-Item artifacts/packages -Recurse -Force }
dotnet pack Automotive.Net.slnx -c Release
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Write-Output "$((Get-ChildItem artifacts/packages -Filter *.nupkg).Count) packages, version $version"
