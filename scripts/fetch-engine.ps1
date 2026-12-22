param(
    [string]$Destination = (Join-Path (Split-Path -Parent $PSScriptRoot) "third_party\spui")
)

$ErrorActionPreference = "Stop"
$api = "https://api.github.com/repos/TrustTunnel/TrustTunnelClient/releases/latest"
$headers = @{ "User-Agent" = "SpuiUI-setup" }

Write-Host "Looking up the latest TrustTunnel Client release..."
$release = Invoke-RestMethod -Uri $api -Headers $headers
$asset = $release.assets | Where-Object { $_.name -like "*windows-x86_64*.zip" } | Select-Object -First 1
if (-not $asset) { throw "No windows-x86_64 zip asset in $($release.tag_name)" }

$temp = Join-Path ([System.IO.Path]::GetTempPath()) ("spui-engine-" + [Guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Force $temp | Out-Null
try {
    $zip = Join-Path $temp "engine.zip"
    Write-Host "Downloading $($asset.name) ($([math]::Round($asset.size / 1MB, 1)) MB)..."
    Invoke-WebRequest -Uri $asset.browser_download_url -OutFile $zip -Headers $headers
    $extract = Join-Path $temp "extract"
    Expand-Archive -Path $zip -DestinationPath $extract -Force
    $exe = Get-ChildItem $extract -Recurse -Filter "trusttunnel_client.exe" | Select-Object -First 1
    if (-not $exe) { throw "trusttunnel_client.exe not found in the archive" }

    New-Item -ItemType Directory -Force $Destination | Out-Null
    $files = @{
        "trusttunnel_client.exe" = "spui_client.exe"
        "wintun.dll" = "wintun.dll"
        "LICENSE.txt" = "LICENSE.txt"
        "WINTUN_LICENSE.txt" = "WINTUN_LICENSE.txt"
    }
    foreach ($sourceName in $files.Keys) {
        $source = Join-Path $exe.DirectoryName $sourceName
        if (Test-Path $source) { Copy-Item $source (Join-Path $Destination $files[$sourceName]) -Force }
    }
    Write-Host "Installed TrustTunnel Client $($release.tag_name) into $Destination"
}
finally {
    Remove-Item $temp -Recurse -Force -ErrorAction SilentlyContinue
}
