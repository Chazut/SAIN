int checks = 0;
var mover = new Mover();
void Tick(float t, bool patrol, string reason)
{
    mover.Tick(t);
    if (mover.Player.MovementContext._isInPatrol != patrol) throw new Exception(reason);
    checks++;
}
Tick(1, true, "No combat history");
mover.Combat(2);
Tick(2, false, "Contact raises the weapon");
Tick(26.9f, false, "Hold the weapon inside the configured window");
Tick(27, false, "Inclusive deadline");
Tick(27.1f, true, "Return to patrol on the next stance update");
mover.Combat(30);
Tick(31, false, "Next combat has a fresh window");
mover.Bot.GoalEnemy = new();
Tick(56, false, "Contact at expiry takes precedence");
mover.Bot.GoalEnemy = null;
mover.BotOwner.Medecine.Using = true;
Tick(57, false, "Avoid changing stance during treatment");
mover.BotOwner.Medecine.Using = false;
Tick(58, true, "Treatment completed");
mover.Combat(60);
mover.GlobalSettings.General.HoldPostCombatReady = false;
Tick(61, true, "Disabled preset preserves native patrol");
#if SPT5
if (mover.ReadyForWeaponCheck()) throw new Exception("A weapon check should first drop patrol stance");
Tick(61.5f, false, "No patrol during the weapon check settling window");
if (mover.ReadyForWeaponCheck()) throw new Exception("Weapon check started before the animator settled");
Tick(61.7f, false, "Patrol stays down until the check begins");
if (!mover.ReadyForWeaponCheck()) throw new Exception("Weapon check never became ready");
var firearm = (Player.FirearmController)mover.Player.HandsController;
firearm.CurrentHandsOperation = new Player.FirearmController.UtilityOperation();
Tick(64, false, "An active weapon check outlasts the minimum hold");
firearm.CurrentHandsOperation = null;
Tick(65, true, "Patrol resumes after the weapon check");
// A patrol layer can ask the game to reload without changing the combat layer.
mover.BotOwner.WeaponManager.Reload.Reloading = true;
firearm.ReloadOperation = true;
Tick(65.3f, false, "A reload already underway must release an existing patrol stance");
mover.BotOwner.WeaponManager.Reload.Reloading = false;
Tick(66, false, "Hands still reloading after the bot reload flag cleared");
Tick(90, false, "A long operation must finish before the weapon is lowered");
firearm.ReloadOperation = false;
Tick(91, true, "Patrol resumes without needing an enemy");
firearm.ReloadOperation = true;
Tick(92, false, "A hands reload alone releases an existing patrol stance");
firearm.ReloadOperation = false;
Tick(93, true, "Normal patrol after the hands reload");
firearm.CurrentHandsOperation = new Player.FirearmController.UtilityOperation();
Tick(94, false, "A game weapon check started in patrol also needs the weapon raised");
firearm.CurrentHandsOperation = null;
Tick(95, true, "Normal patrol after the game weapon check");

// The ADAR stayed in this left-hand state after patrol had already been dropped.
var anim = new Animator();
firearm._weaponPrefab = new() { _animator = anim };
void ExpectCheck(float t, bool ready, int reads, string reason)
{
    Time.time = t;
    if (mover.ReadyForWeaponCheck() != ready || anim.Reads != reads) throw new Exception(reason);
    checks++;
}
ExpectCheck(96, false, 1, "Drop patrol with an idle animator");
anim.State = -2137829858; // Hands.L ACTIONS START on the ADAR
ExpectCheck(96.2f, false, 1, "Do not poll while patrol settles");
ExpectCheck(96.7f, false, 2, "A left-hand action can outlast the patrol drop");
ExpectCheck(97.2f, false, 2, "Repeated requests must not poll the animator every frame");
ExpectCheck(97.4f, false, 3, "Still busy on retry");
Tick(98.1f, true, "Waiting on the left hand must not keep extending the patrol hold");
ExpectCheck(98.2f, false, 4, "Do not interrupt the left-hand action to drop patrol");
Tick(98.4f, true, "Leave the stance alone while the animator is occupied");
anim.State = -1479210739; // Hands.IDLE
ExpectCheck(99, false, 5, "Recovery must still drop patrol");
ExpectCheck(99.7f, true, 6, "A recovered animator allows the check after settling");
anim.State = -2137829858;
anim.enabled = false;
ExpectCheck(100, true, 6, "Do not read a disabled animator");
anim.enabled = true;
anim.layerCount = 0;
ExpectCheck(102, true, 6, "Do not read a missing base layer");
firearm._weaponPrefab._animator = null;
ExpectCheck(103, true, 6, "Missing animator retains normal eligibility");
mover.Player.HandsController = new object();
ExpectCheck(104, true, 6, "Other hands are unaffected");
mover.Player.HandsController = firearm;
firearm._weaponPrefab._animator = anim;
anim.layerCount = 1;
anim.State = -1821557201;
ExpectCheck(105, false, 7, "The AUG can remain in RELOAD IN after the hands operation ended");
anim.State = -1479210739;
ExpectCheck(105.4f, false, 7, "Do not poll a pending animation every frame");
ExpectCheck(105.8f, true, 8, "Allow the chamber check once the weapon is idle");
#endif
Console.WriteLine($"{checks} native post-combat stance transitions passed.");

internal partial class Mover
{
    internal readonly Settings GlobalSettings = new();
    internal readonly Owner BotOwner = new();
    internal readonly BotState Bot = new();
    internal readonly Player Player = new();
    float _lastCombatTime = float.NegativeInfinity, _nextChangeStanceTime;
    const float CHANGE_STANCE_INTERVAL = .05f;
    readonly bool _wantLeftStance = false;
    internal void Combat(float t) => _lastCombatTime = t;
    internal void Tick(float t) { Time.time=t; UpdateStance(t); }
}
internal static class Time { internal static float time; }
internal class Settings { internal General General = new(); }
internal class General { internal bool HoldPostCombatReady = true; internal float PostCombatReadySeconds = 25; }
internal class BotState
{
    internal object GoalEnemy;
    internal string ProfileId => "observer";
}
internal class Owner
{
    internal Movement Mover = new();
    internal Interaction DoorOpener = new();
    internal Manager WeaponManager = new();
    internal Medicine Medecine = new();
}
internal class Movement { internal EBotMoverState CurrentState { get; set; } }
internal enum EBotMoverState { Normal, NearDoor }
internal class Interaction { internal bool Interacting { get; set; } }
internal class Manager { internal Reload Reload = new(); }
internal class Reload { internal bool Reloading { get; set; } }
internal class Medicine { internal bool Using; }
internal class Player
{
    internal MovementContext MovementContext = new();
    internal object HandsController = new FirearmController();
    internal class FirearmController
    {
#if SPT5
        internal class UtilityOperation { }
        internal object CurrentHandsOperation;
        internal WeaponPrefab _weaponPrefab;
#endif
        internal bool IsAiming => false;
        internal bool IsInRemoveOperation() => false;
        internal bool ReloadOperation { get; set; }
        internal bool IsInReloadOperation() => ReloadOperation;
        internal bool IsInventoryOpen() => false;
        internal bool IsInInteractionStrictCheck() => false;
        internal bool IsInSpawnOperation() => false;
        internal bool IsHandsProcessing() => false;
    }
}
#if SPT5
internal class WeaponPrefab { internal Animator _animator; }
internal class Animator
{
    internal bool enabled = true;
    internal int layerCount = 1, State = -1479210739, Reads;
    internal static int StringToHash(string name) =>
        name switch
        {
            "Hands.L ACTIONS START" => -2137829858,
            "Hands.RELOAD IN" => -1821557201,
            _ => throw new Exception("Unexpected animator state")
        };
    internal AnimatorStateInfo GetCurrentAnimatorStateInfo(int layer)
    {
        if (layer != 0) throw new Exception("Expected the weapon base layer");
        Reads++;
        return new(State);
    }
}
internal readonly record struct AnimatorStateInfo(int fullPathHash);
#endif
internal class MovementContext
{
    internal bool IsSprintEnabled { get; set; }
    internal bool _isInPatrol;
    internal void SetPatrol(bool value) => _isInPatrol = value;
    internal LeftStanceController LeftStanceController => null;
}
internal class LeftStanceController { internal bool LeftStance; internal void ToggleLeftStance()=>LeftStance=!LeftStance; }
internal static class TacticalRoleScope { internal static bool Supports(BotState _) => true; }
internal static class TacticalIntegration { internal static bool Allows(BotState _) => true; }
