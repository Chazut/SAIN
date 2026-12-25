param(
    [string]$SPTPath = $env:SPTPath,
    [ValidateSet('4.1', '5.0')][string]$SPTVersion = '4.1'
)
$ErrorActionPreference = 'Stop'

# Nested harness scripts and their dotnet processes must select the same build.
$previousVersion = $env:SPTVersion
$previousPath = $env:SPTPath
try {
    $env:SPTVersion = $SPTVersion
    if ($SPTPath) { $env:SPTPath = (Resolve-Path -LiteralPath $SPTPath).Path }
    foreach ($section in 'Unit', 'Harnesses') {
        $projects = Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot $section) -Directory | Sort-Object Name
        foreach ($project in $projects) {
            Write-Host "SPT $SPTVersion - $section/$($project.Name)"
            $runner = Join-Path $project.FullName 'Verify.ps1'
            if (Test-Path -LiteralPath $runner) {
                & $runner
            } else {
                $projectFile = Join-Path $project.FullName ($project.Name + '.csproj')
                dotnet run --project $projectFile -c Release -p:BuildInParallel=false
            }
            if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
        }
    }
} finally {
    $env:SPTVersion = $previousVersion
    $env:SPTPath = $previousPath
}

$readers = Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'Raid') -Directory | Sort-Object Name
foreach ($reader in $readers) {
    if (Get-ChildItem -LiteralPath $reader.FullName -Filter 'test_*.py' -File) {
        python -B -m unittest discover -s $reader.FullName
        if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    }
}
