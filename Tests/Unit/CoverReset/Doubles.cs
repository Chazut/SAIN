using System.Text;
using EFT;
using SAIN.Components;
using SAIN.Preset.Shared.Enums;
using SAIN.SAINComponent.Classes.EnemyClasses;
using SAIN.SAINComponent.SubComponents.CoverFinder;
using UnityEngine;

namespace UnityEngine
{
    internal static class Time { public static float time; }
    internal static class Random { public static float Range(float min, float max) => min; }
    internal struct Color { public static Color white, yellow; }
}

namespace EFT
{
    public enum BotLogicDecision { none }
    public class AICoreLayer<T> { public string Name() => ""; }

    // One object stands in for the owner and the parts of it these files touch
    public class BotOwner
    {
        public BotComponent Component;
        public BotOwner Brain => this;
        public BotOwner BaseBrain => this;
        public event Action<AICoreLayer<BotLogicDecision>> OnLayerChangedTo { add { } remove { } }
        public BotOwner PatrollingData => this;
        public void Pause() { }
        public BotOwner WeaponManager => this;
        public BotOwner Reload => this;
        public bool Reloading;
        public BotOwner Medecine => this;
        public bool Using;
        public T GetComponent<T>() where T : class => Component as T;
        public BotOwner GetPlayer => this;
        public Vector3 Position, PositionOnWayInner, _lastGoodCastPoint, _prevSuccessLinkedFrom, _prevLinkPos;
        public float _lastGoodCastPointTime, _prevPosLinkedTime;
        public BotOwner Mover => this;
        public void Stop() { }
        public void SetPlayerToNavMesh(Vector3 point) { }
        public void SetPlayerToNavMesh(Vector3 point, Vector3 move, out bool terrain) => terrain = false;
    }
}

namespace DrakiaXYZ.BigBrain.Brains
{
    public abstract class CustomLayer(BotOwner owner, int priority)
    {
        public class ActionData { }
        public class Action(Type type, string reason) { public Type Type = type; public string Reason = reason; }
        public BotOwner BotOwner = owner;
        public int Priority = priority;
        public abstract string GetName();
        public abstract bool IsActive();
        public abstract Action GetNextAction();
        public abstract bool IsCurrentActionEnding();
        public virtual void BuildDebugText(StringBuilder text) { }
    }

    public abstract class CustomLogic(BotOwner owner)
    {
        public BotOwner BotOwner = owner;
        public virtual void Start() { }
        public virtual void Stop() { }
        public abstract void Update(CustomLayer.ActionData data);
        public virtual void BuildDebugText(StringBuilder text) { }
    }
}

namespace SAIN.Components
{
    public class BotManagerComponent
    {
        public static BotManagerComponent Instance = new();
        public bool GetSAIN(BotOwner owner, out BotComponent bot) => (bot = owner.Component) != null;
    }

    public class BotComponent
    {
        public Enemy GoalEnemy;
        public SAIN.Layers.IBotAction CurrentAction;
        public SAIN.Models.Enums.ESAINLayer ActiveLayer;
        public readonly DecisionDouble Decision = new();
        public readonly CoverDouble Cover = new();
        public readonly MoverDouble Mover = new();
        public BotComponent BotActivation => this;
        public void SetCurrentAction(SAIN.Layers.IBotAction action) => CurrentAction = action;
        public BotComponent Medical => this;
        public BotComponent Surgery => this;
        public bool Tactical;
        public BotComponent SquadCombat => this;
        public string Mode;
        public DoorDouble DoorTactic;
        public MoverDouble ContactMotion => Mover;
        public SAIN.SAINComponent.Classes.SAINShootData Shoot = new();
        public MoverDouble Suppression => Mover;
        public MoverDouble Aim => Mover;
        public MoverDouble Steering => Mover;
        public BotComponent EnemyController => this;
        public SAIN.SAINComponent.Classes.EnemyClasses.EnemyList KnownEnemies = new();
        public SAIN.Preset.Shared.GlobalSettings.GlobalSettingsClass Info = new();
        public PlayerDouble Player = new();
        public TransformDouble Transform = new();
    }

    public class PlayerDouble
    {
        public PlayerDouble MovementContext => this;
        public bool CanProne, IsInPronePose;
        public float PoseLevel = 1;
    }

    public class TransformDouble
    {
        public Vector3 EyePosition, Position;
        public TransformDouble NavData => this;
        public Vector3 Right() => Vector3.right;
        public Vector3 Left() => Vector3.left;
    }

    public class DoorDouble
    {
        public string Plan;
        public bool TickRecovery(ECombatDecision decision) => false;
    }

    public class DecisionDouble
    {
        public event Action<ECombatDecision, ESquadDecision, ESelfActionType, Enemy, BotComponent> OnDecisionMade;
        public DecisionDouble DecisionManager => this;
        public DecisionDouble EnemyDecisions => this;
        public ECombatDecision CurrentCombatDecision;
        public ESquadDecision CurrentSquadDecision;
        public ESelfActionType CurrentSelfDecision;
        public int Observed;
        public void ObserveStartedAction(SAIN.Layers.IBotAction action) => Observed++;
        public void StopWithdrawalRoute() { }
        public bool MoveAway(Enemy enemy) => false;

        public void Make(BotComponent bot, ECombatDecision solo, ESelfActionType self, Enemy enemy)
        {
            CurrentCombatDecision = solo;
            CurrentSelfDecision = self;
            bot.GoalEnemy = enemy;
            OnDecisionMade?.Invoke(solo, CurrentSquadDecision, self, enemy, bot);
        }
    }

    public class CoverDouble
    {
        public CoverPoint CoverInUse, CoverPoint_MovingTo;
        public List<CoverPoint> CoverPoints = [];
        public string CoverSeekingState;
        public bool SprintingToCover;
        public bool CanTreat;
        public CoverPoint MedicalCoverAtFeet() => CoverInUse;
        public bool CanStartTreatmentHere() => CanTreat;
        public void StopSeekingCover() => CoverInUse = CoverPoint_MovingTo = null;
        public void RememberShift(object action) { }
        public void RememberMedicalCover() { }
        public void UpdateCover(Enemy enemy) { }
        public bool TrySetProneConditional(Enemy enemy) => false;
        public bool SteerCoverWalker(Enemy enemy, bool busy) => false;
    }

    public class MoverDouble
    {
        public MoverDouble Pose => this;
        public MoverDouble Prone => this;
        public MoverDouble Lean => this;
        public MoverDouble DogFight => this;
        public MoverDouble ActivePath;
        public bool Crawling, Running, IsSuppressed;
        public void SetPoseToCover(Enemy enemy) { }
        public void SetProne(bool value) { }
        public void SetTargetMoveSpeed(float value) { }
        public void FastLean(LeanSetting lean) { }
        public LeanSetting FindLeanFromBlindCornerAngle(Enemy enemy) => LeanSetting.None;
        public void ResetDogFightStatus() { }
        public void ResetSuppressing() { }
        public void ResetAction() { }
        public void LoseAimTarget() { }
        public bool TrySuppressAnyEnemy(Enemy enemy, EnemyList known) => false;
        public bool SteerByPriority(Enemy enemy, bool look = true) => true;
        public void LookToLastKnownEnemyPosition(Enemy enemy) { }
    }
}

namespace SAIN.Components.BotController
{
    internal class BotSpawnController
    {
        public static BotSpawnController Instance = new();
        public BotComponent GetSAIN(BotOwner owner) => owner.Component;
    }
}

namespace SAIN.Extensions
{
    internal static class OwnerState { public static bool IsBotActive(this BotOwner owner) => true; }
}

namespace SAIN.Helpers
{
    internal static class Vector { public static bool Raycast(Vector3 from, Vector3 to, int mask) => false; }
    internal static class LayersMaskController { public const int HighPolyWithTerrainMask = 0; }
}

namespace SAIN.Preset.Shared.GlobalSettings
{
    public class GlobalSettingsClass
    {
        public static GlobalSettingsClass Instance = new();
        public GlobalSettingsClass FileSettings => this;
        public GlobalSettingsClass Move => this;
        public bool PRONE_TOGGLE, LEAN_INCOVER_TOGGLE;
    }
}

namespace SAIN.SAINComponent.Classes
{
    public class SAINShootData { public bool ShootAnyVisibleEnemies(Enemy enemy) => false; }
}

namespace SAIN.SAINComponent.Classes.Mover
{
    public struct BotPathCorner { }
}

namespace SAIN.SAINComponent.Classes.EnemyClasses
{
    public class EnemyList { }
    public class Enemy { public bool IsVisible, Seen, CanShoot; public float TimeSinceSeen; }
}

namespace SAIN.SAINComponent.SubComponents.CoverFinder
{
    public class CoverPoint
    {
        public CoverPoint HardData => this;
        public CoverPoint PathData => this;
        public int Id;
        public float Value, CoverHeight, PathLength;
        public CoverStatus PathDistanceStatus, StraightDistanceStatus;
        public float GetDistance(Vector3 from) => 0;
    }
}

namespace SAIN.Layers
{
    internal static class DebugOverlay
    {
        public static void AddBaseInfo(BotComponent bot, BotOwner owner, StringBuilder text) { }
        public static void AddMoveData(BotComponent bot, StringBuilder text) { }
        public static void AppendLabeledValue(this StringBuilder text, string label, string value, Color a, Color b, bool c) { }
    }
}

namespace SAIN.Layers.Combat.Solo
{
    using DrakiaXYZ.BigBrain.Brains;

    internal class PlainAction(BotOwner owner, string name) : BotAction(owner, name)
    {
        public override void Update(CustomLayer.ActionData data) { }
    }

    internal class SearchAction(BotOwner owner) : PlainAction(owner, nameof(SearchAction));
    internal class SquadCombatAction(BotOwner owner) : PlainAction(owner, nameof(SquadCombatAction));
    internal class MoveToEngageAction(BotOwner owner) : PlainAction(owner, nameof(MoveToEngageAction));
    internal class MeleeAttackAction(BotOwner owner) : PlainAction(owner, nameof(MeleeAttackAction));
    internal class FightZombiesAction(BotOwner owner) : PlainAction(owner, nameof(FightZombiesAction));
    internal class RushEnemyAction(BotOwner owner) : PlainAction(owner, nameof(RushEnemyAction));
    internal class DoorTacticAction(BotOwner owner) : PlainAction(owner, nameof(DoorTacticAction));
    internal class ThrowGrenadeAction(BotOwner owner) : PlainAction(owner, nameof(ThrowGrenadeAction));
    internal class StandAndShootAction(BotOwner owner) : PlainAction(owner, nameof(StandAndShootAction));
    internal class FreezeAction(BotOwner owner) : PlainAction(owner, nameof(FreezeAction));
}

namespace SAIN.Layers.Combat.Solo.Cover
{
    internal class DoSurgeryAction(BotOwner owner) : PlainAction(owner, nameof(DoSurgeryAction));
    internal class ShiftCoverAction(BotOwner owner) : PlainAction(owner, nameof(ShiftCoverAction));
}
