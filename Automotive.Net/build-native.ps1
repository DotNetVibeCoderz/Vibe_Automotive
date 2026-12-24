# Builds the optional Rust kernels and copies them where the package expects them.
param([string]$Rid = 'win-x64', [string]$Target = '')
$ErrorActionPreference = 'Stop'
$crate = Join-Path $PSScriptRoot 'native/automotive-native'
$options = @('build', '--release', '--manifest-path', "$crate/Cargo.toml")
if ($Target) { $options += '--target', $Target }
cargo @options
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
$file = if ($Rid -like 'win-*') { 'automotive_native.dll' } elseif ($Rid -like 'osx-*') { 'libautomotive_native.dylib' } else { 'libautomotive_native.so' }
$destination = Join-Path $PSScriptRoot "src/Foundation/Automotive.Net.Native/runtimes/$Rid/native"
New-Item -ItemType Directory -Force $destination | Out-Null
$built = if ($Target) { "$crate/target/$Target/release/$file" } else { "$crate/target/release/$file" }
Copy-Item $built $destination -Force
Write-Output "$destination/$file"
