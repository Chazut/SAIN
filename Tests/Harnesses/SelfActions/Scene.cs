// Only the surrounding game state is simulated. Verify.ps1 links the production methods.
internal enum ESelfActionType { None, Reload, FirstAid, Stims, Surgery }
internal enum ETagStatus { Healthy, Injured, BadlyInjured, Dying, Aware, Combat }
internal enum EPathDistance { VeryClose, Close, Mid, Far, VeryFar }
internal enum ECoverSeekingState { None, NoCover, MovingToCover, HoldInCover }
internal enum EPhraseTrigger { OnFight, Rat, OnLostVisual, OnEnemyConversation, NoisePhrase, NeedMedkit, OnYourOwn }
internal enum EExtractReason { None, Injured }
internal enum SAINSoundType { FootStep, Conversation, Shot }
internal interface IMedsController;

internal static class Interop { public static T TryCast<T>(this object value) where T : class => value as T; }
internal static class Time { public static float time; }
internal static class EFTMath { public static bool RandomBool(float chance) => true; }
internal static class Logger { public static bool InfoEnabled => false; public static void LogInfo(string text) { } }
internal static class SoundTypes { public static bool IsGunShot(this SAINSoundType type) => type == SAINSoundType.Shot; }
internal static class TacticalFirstAid { public static bool Scoped(Scene bot) => false; }
internal static class TacticalRoleScope { public static bool OwnsNativeCorrections(Scene bot) => false; }
internal class EnemyPlace;
internal class EnemyList : List<Enemy>;

internal class Enemy
{
    public bool Seen = true, IsVisible, InLineOfSight, EnemyLookingAtMe;
    public float TimeSinceSeen, TimeSinceLastKnownUpdated, RealDistance;
    public float TimeSinceSeenOrKnown => Seen ? TimeSinceSeen : TimeSinceLastKnownUpdated;
    public bool Heard => true;
    public EPathDistance EPathDistance = EPathDistance.Far;
    public float PathLength = 100;
    public Enemy Path => this;
    public Enemy Status => this;
    public bool ShotAtMe, ShotMe;
    public bool CheckValid() => true;

    public static Enemy OnlyHeard(float ago) => new() { Seen = false, TimeSinceSeen = -1, TimeSinceLastKnownUpdated = ago };
}

internal partial class Scene
{
    private Scene Bot => this;
    private Scene BotOwner => this;
    private Scene Player => this;
    private Scene Decision => this;
    private Scene SelfActionDecisions => this;
    private Scene Medical => this;
    private Scene Medecine => this;
    private Scene Surgery => this;
    private Scene Cover => this;
    private Scene EnemyController => this;
    private Scene Memory => this;
    private Scene Health => this;
    private Scene Extract => this;
    private Scene Info => this;
    private Scene PersonalitySettings => this;
    private Scene General => this;
    private Scene Talk => this;
    private Scene GroupTalk => this;
    private readonly TreatmentWatch _treatment = new();
    private class TreatmentWatch { public bool TimedOut(float now, bool operation, bool hands) => false; }
    private object HandsController => null;
    private string name => "bot";

    public EnemyList KnownEnemies = [];
    public Enemy GoalEnemy;
    public bool HasEnemy => GoalEnemy != null;
    public float TimeSinceShot = 100;
    public ETagStatus HealthStatus = ETagStatus.Injured;

    // Self actions
    public ESelfActionType CurrentSelfAction;
    public float ChangeDecisionTime;
    private float _nextCheckHealTime, _aidPartStart, _aidChainStart, _waitStartTime, _nextCheckEnemiesTime = -1;
    private bool _aidUsedInChain, _aidUsedOnPart, _allClear;
    private ESelfActionType _timedSelfAction;
    public bool HeavyBleeding, StimDue, KitReady, AreaClearForSurgery;
    public ECoverSeekingState CoverSeekingState = ECoverSeekingState.MovingToCover;
    private readonly ItemUse Stimulators = new(), SurgicalKit = new();
    private class ItemUse { public bool Using; public void CancelCurrent() { } }
    private bool Tactical => false;
    private bool CheckRelaxed() => false;
    private bool CheckCanStartUsingKit() => KitReady;
    private bool startUseStims() => StimDue;
    private bool startFirstAid() => false;
    private bool ShouldDelayFirstAid() => false;
    private ESelfActionType ChooseCombatCare() => ESelfActionType.None;
    private bool checkContinueFirstAid(out ESelfActionType decision) { decision = ESelfActionType.None; return false; }
    private bool checkContinueReload(float time, Enemy enemy) => false;
    private void ClearMedicalCover() { }
    private void TryCancelHeal() { }

    // One pass of the self action rules, the way GetDecision runs them
    private ESelfActionType Decide()
    {
        if (!CheckContinueSelfAction(out var decision, GoalEnemy) && !StartBotHeal(ref decision))
        {
            decision = ESelfActionType.None;
        }

        if (decision != CurrentSelfAction)
        {
            CurrentSelfAction = decision;
            ChangeDecisionTime = Time.time;
        }

        return decision;
    }

    // Doors, talk and extraction
    public bool KickOpenAllDoors, IsUnderFire;
    private bool ConstantTaunt => false;
    private bool FrequentTaunt => true;
    private bool canTauntEnemy(Enemy enemy) => true;
    private EPhraseTrigger? tauntTrigger() => EPhraseTrigger.OnFight;
    private int said;
    private bool Say(EPhraseTrigger trigger, ETagStatus mask, bool group) { said++; return true; }
    private bool GroupSay(EPhraseTrigger trigger, object mask, bool delay, float chance) => true;
    private void TalkAfterDelay(EPhraseTrigger trigger, ETagStatus mask, float delay) => said++;
    private bool CanTalk => true;
    private bool IsSpeaking => false;
    private bool BotActive => true;
    private bool FriendIsClose => true;
    private float _hearNoiseTime, _hearNoiseMaxDist = 70, _hearNoiseChance = 40, _hearNoiseFreq = 1;
    private bool Dying => true;
    private Scene FirstAid => this;
    private bool HaveSmth2Use => false;
    private float _nextSayNeedMedsTime, _nextSayImLeavingTime;
    private bool Logged;
    private EExtractReason ExtractReason;
}
