param([string]$Assembly)
$ErrorActionPreference = 'Stop'
if (-not $Assembly) {
    dotnet build (Join-Path $PSScriptRoot '../../../SAIN/SAIN.csproj') -c Release -v:q
    if ($LASTEXITCODE) { exit $LASTEXITCODE }
    $target = if ($env:SPTVersion) { $env:SPTVersion } else { '4.1' }
    $Assembly = Join-Path $PSScriptRoot "../../../Build/$target/BepInEx/plugins/SAIN/SAIN.dll"
}
dotnet run --project (Join-Path $PSScriptRoot 'ContactBindings.csproj') -c Release -- $Assembly
exit $LASTEXITCODE
