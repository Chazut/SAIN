param([string]$FikaCore, [string]$SPTPath = $env:SPTPath, [ValidateSet('4.1', '5.0')][string]$SPTVersion = '4.1')
$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path "$PSScriptRoot/../../..").Path
$runner = "$repo/Tests/Unit/TacticalEditorView"
$properties = @("-p:SPTVersion=$SPTVersion")
if ($SPTPath) { $properties += "-p:SPTPath=$((Resolve-Path -LiteralPath $SPTPath).Path)" }
dotnet build "$repo/SAIN/SAIN.csproj" -c Release -m:1 -v:q @properties
if ($LASTEXITCODE) { exit $LASTEXITCODE }
dotnet build "$runner/TacticalEditorView.csproj" -c Release -m:1 -v:q @properties
if ($LASTEXITCODE) { exit $LASTEXITCODE }
# Each process loads the actual packaged Razor assembly. No live profile or server is opened.
$sandboxRoot = [IO.Directory]::CreateTempSubdirectory('sain-package-editor-').FullName
try {
    $modes = @('Solo')
    if ($FikaCore) { $modes += 'Fika' }
    foreach ($mode in $modes) {
        $install = Join-Path $sandboxRoot $mode
        $server = Join-Path $install 'SPT_Runtime/user/mods/Solarint-SAIN-ServerMod'
        [void][IO.Directory]::CreateDirectory($server)
        Copy-Item "$runner/bin/Release/net10.0/*" $server -Recurse -Force
        Copy-Item "$repo/Build/$SPTVersion/SPT_Runtime/user/mods/Solarint-SAIN-ServerMod/*" $server -Recurse -Force
        Copy-Item "$repo/Build/$SPTVersion/BepInEx" $install -Recurse
        $arguments = @('--installed')
        if ($mode -eq 'Fika') {
            $folder = [IO.Directory]::CreateDirectory("$install/BepInEx/plugins/Fika")
            Copy-Item -LiteralPath $FikaCore -Destination $folder.FullName
            $arguments += '--fika'
        }
        dotnet "$server/TacticalEditorView.dll" @arguments
        if ($LASTEXITCODE) { exit $LASTEXITCODE }
    }
} finally {
    $base = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd([IO.Path]::DirectorySeparatorChar)
    $target = [IO.Path]::GetFullPath($sandboxRoot)
    if ([IO.Path]::GetDirectoryName($target) -eq $base -and [IO.Path]::GetFileName($target).StartsWith('sain-package-editor-')) {
        Remove-Item -LiteralPath $target -Recurse -Force
    }
}
