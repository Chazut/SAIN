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
