param(
    [string]$Destination = (Join-Path (Split-Path -Parent $PSScriptRoot) "third_party\saturn"),
    [string]$Version = "1.3.0",
    [string]$ExpectedSha256 = "3c149e575fc3614cc184030b6a5188dc57f3d9c5cb91a264de6206d4416e5338"
)

$ErrorActionPreference = "Stop"
$assetName = "trusttunnel_client-v$Version-windows-x86_64.zip"
$url = "https://github.com/TrustTunnel/TrustTunnelClient/releases/download/v$Version/$assetName"
$headers = @{ "User-Agent" = "Saturn-Windows-Setup" }

$temp = Join-Path ([System.IO.Path]::GetTempPath()) ("saturn-engine-" + [Guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Force $temp | Out-Null
try {
    $zip = Join-Path $temp $assetName
    Write-Host "Downloading TrustTunnel Client v$Version ($assetName)..."
    Invoke-WebRequest -Uri $url -OutFile $zip -Headers $headers

    if (-not [string]::IsNullOrWhiteSpace($ExpectedSha256)) {
        $actual = (Get-FileHash -Algorithm SHA256 -Path $zip).Hash.ToLowerInvariant()
        $expected = $ExpectedSha256.Trim().ToLowerInvariant()
        if ($actual -ne $expected) {
            throw "SHA-256 mismatch for $assetName (expected $expected, got $actual)"
        }
        Write-Host "Verified SHA-256: $actual"
    }

    $extract = Join-Path $temp "extract"
    Expand-Archive -Path $zip -DestinationPath $extract -Force
    $exe = Get-ChildItem $extract -Recurse -Filter "trusttunnel_client.exe" | Select-Object -First 1
    if (-not $exe) { throw "trusttunnel_client.exe not found in the archive" }

    New-Item -ItemType Directory -Force $Destination | Out-Null
    $files = @{
        "trusttunnel_client.exe" = "saturn_client.exe"
        "wintun.dll" = "wintun.dll"
        "LICENSE.txt" = "LICENSE.txt"
        "LICENSE" = "LICENSE.txt"
        "WINTUN_LICENSE.txt" = "WINTUN_LICENSE.txt"
    }
    foreach ($sourceName in $files.Keys) {
        $source = Join-Path $exe.DirectoryName $sourceName
        if (Test-Path $source) { Copy-Item $source (Join-Path $Destination $files[$sourceName]) -Force }
    }
    Write-Host "Installed TrustTunnel Client v$Version into $Destination"
}
finally {
    Remove-Item $temp -Recurse -Force -ErrorAction SilentlyContinue
}
