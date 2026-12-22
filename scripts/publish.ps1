param(
    [string]$Runtime = "win-x64",
    [switch]$FrameworkDependent
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$output = Join-Path $root "publish"
$selfContained = -not $FrameworkDependent

Write-Host "Publishing Spui UI ($Runtime, self-contained: $selfContained) to $output"
dotnet publish (Join-Path $root "src\Spui.App\Spui.App.csproj") `
    -c Release `
    -r $Runtime `
    --self-contained $selfContained `
    -p:PublishReadyToRun=false `
    -o $output

if (-not (Test-Path (Join-Path $output "engine\spui_client.exe"))) {
    throw "Publish finished, but engine\spui_client.exe is missing. Run scripts\fetch-engine.ps1 and retry."
}

Write-Host "Done: $output"
Get-ChildItem $output | Select-Object Name, Length | Format-Table -AutoSize
