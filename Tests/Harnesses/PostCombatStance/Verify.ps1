$ErrorActionPreference = 'Stop'
$file = Join-Path $PSScriptRoot '../../../SAIN/Classes/Bot/Mover/SAINMoverClass.cs'
$source = Get-Content -Raw -LiteralPath $file
$signatures = @('internal bool HoldingPostCombatReady', 'private bool WantsPatrolStance()', 'private bool CanSetPatrol()', 'private void UpdateStance(float time)')
$checkFields = ''
if ($env:SPTVersion -eq '5.0') {
    $checkFields = [regex]::Match($source, '(?ms)^    private const float WEAPON_CHECK_SETTLE_TIME .*?^    private float _patrolDroppedForCheckAt[^;]*;').Value
    if (!$checkFields) { throw 'Missing native weapon check timing fields' }
    $signatures += 'public bool ReadyForWeaponCheck()', 'private static bool InWeaponCheck(Player.FirearmController firearmController)'
}
$methods = foreach ($signature in $signatures) {
    $member = [regex]::Match($source, '(?ms)^    ' + [regex]::Escape($signature) + '\s*\{.*?^    }')
    if (!$member.Success) { throw "Missing native stance member $signature" }
    $member.Value
}
$generated = Join-Path $PSScriptRoot 'obj/NativeStance.cs'
[void](New-Item -ItemType Directory -Force (Split-Path $generated))
Set-Content -LiteralPath $generated -Encoding utf8 -Value (@('internal partial class Mover {') + $checkFields + $methods + '}')
dotnet run --project (Join-Path $PSScriptRoot 'PostCombatStance.csproj') -c Release
exit $LASTEXITCODE
