param(
    [string]$Runtime = "win-x64",
    [switch]$FrameworkDependent
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$output = Join-Path $root "publish"
$selfContained = -not $FrameworkDependent

Write-Host "Publishing TrustTunnel UI ($Runtime, self-contained: $selfContained) to $output"
dotnet publish (Join-Path $root "src\TrustTunnel.App\TrustTunnel.App.csproj") `
    -c Release `
    -r $Runtime `
    --self-contained $selfContained `
    -p:PublishReadyToRun=false `
    -o $output

if (-not (Test-Path (Join-Path $output "engine\trusttunnel_client.exe"))) {
    throw "Publish finished, but engine\trusttunnel_client.exe is missing. Run scripts\fetch-engine.ps1 and retry."
}

Write-Host "Done: $output"
Get-ChildItem $output | Select-Object Name, Length | Format-Table -AutoSize
