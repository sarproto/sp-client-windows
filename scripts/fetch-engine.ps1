param(
    [string]$Version = "1.0.0",
    [string]$OutDir = "$PSScriptRoot\..\third_party\saturn"
)
$ErrorActionPreference = "Stop"
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null

# Prefer local Release build if sibling saturn repo exists.
$localExe = Join-Path $PSScriptRoot "..\..\saturn\target\release\saturn-client.exe"
if (Test-Path $localExe) {
    Copy-Item $localExe (Join-Path $OutDir "saturn-client.exe") -Force
    Copy-Item (Join-Path $PSScriptRoot "..\..\saturn\LICENSE") (Join-Path $OutDir "LICENSE") -Force
    Write-Host "Copied local saturn-client.exe -> $OutDir"
    exit 0
}

$asset = "saturn-v$Version-windows-x86_64.zip"
$url = "https://github.com/saturn-vpn/saturn/releases/download/v$Version/$asset"
$tmp = Join-Path ([IO.Path]::GetTempPath()) $asset
Invoke-WebRequest -Uri $url -OutFile $tmp -UseBasicParsing
$ext = Join-Path ([IO.Path]::GetTempPath()) ("saturn-ext-" + [Guid]::NewGuid().ToString("N"))
Expand-Archive -Path $tmp -DestinationPath $ext -Force
$exe = Get-ChildItem -Path $ext -Recurse -Filter "saturn-client.exe" | Select-Object -First 1
if (-not $exe) { throw "saturn-client.exe not found in $asset" }
Copy-Item $exe.FullName (Join-Path $OutDir "saturn-client.exe") -Force
Remove-Item $tmp, $ext -Recurse -Force -ErrorAction SilentlyContinue
Write-Host "Installed saturn-client.exe v$Version -> $OutDir"
