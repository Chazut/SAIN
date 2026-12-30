$ErrorActionPreference = 'Stop'
$root = Join-Path $PSScriptRoot '../../../SAIN'
function Read-Member([string]$file, [string]$signature) {
    $source = (Get-Content -Raw -LiteralPath (Join-Path $root $file)).Replace("`r`n", "`n")
    $match = [regex]::Match($source, '(?ms)^    ' + [regex]::Escape($signature) + '\b[^;]*?\n    \{.*?^    }')
    if (!$match.Success) { throw "Missing native code: $signature in $file" }
    return $match.Value
}
$bot = 'Classes/Bot'
$self = "$bot/Decision/SelfActionDecisionClass.cs"
$actions = "$bot/Decision/SAINSelfActionClass.cs"
$constants = foreach ($file in $self, $actions) {
    [regex]::Matches((Get-Content -Raw (Join-Path $root $file)), '(?m)^    private const float [^;]*;') | ForEach-Object Value
}
$methods = @(
    'internal partial class Scene {'
    $constants
    (Read-Member $self 'private bool StartBotHeal')
    (Read-Member $self 'private bool CheckContinueSelfAction')
    (Read-Member $self 'private bool checkContinueSurgery')
    (Read-Member $self 'private bool checkContinueStims')
    (Read-Member $self 'internal float CoverWaitLimit')
    (Read-Member $self 'private float _timeSinceChangeDecision')
    (Read-Member $self 'private bool checkDecisionTooLong')
    (Read-Member $self 'private bool ShallFirstAidCheckEnemy')
    (Read-Member $self 'private static bool CheckReloadByAmmoRemaining')
    (Read-Member $actions 'private bool ReadyForMeds')
    (Read-Member "$bot/Medical/BotSurgery.cs" 'public bool CheckAreaClearForSurgery')
    (Read-Member "$bot/Medical/BotSurgery.cs" 'private bool CheckEnemies')
    (Read-Member "$bot/Doors/DoorOpener.cs" 'private bool WantToKick')
    (Read-Member "$bot/Talk/EnemyTalkClass.cs" 'private bool TauntEnemy')
    (Read-Member "$bot/Talk/GroupTalk.cs" 'private void enemyHeard')
    (Read-Member 'Layers/Extract/ExtractLayer.cs' 'private bool ExtractFromInjury')
    (Read-Member 'Layers/Extract/ExtractLayer.cs' 'private bool HasActiveThreat')
    '}'
)
$generated = Join-Path $PSScriptRoot 'obj/NativeMethods.cs'
[void](New-Item -ItemType Directory -Force (Split-Path $generated))
Set-Content -LiteralPath $generated -Encoding utf8 -Value $methods
dotnet run --project (Join-Path $PSScriptRoot 'SelfActions.csproj') -c Release
exit $LASTEXITCODE
