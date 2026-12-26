using SAIN.Components;
using SAIN.Preset.Shared.Enums;
using SAIN.SAINComponent.Classes.Mover;
using UnityEngine;
using UnityEngine.AI;

namespace UnityEngine
{
    public static class Time
    {
        public static float time;
        public static double timeAsDouble => time;
        public static int frameCount;
        public static void Advance(float seconds) { time += seconds; frameCount++; }
    }
    public struct Vector3(float x, float y, float z)
    {
        public float x = x, y = y, z = z;
        public static Vector3 up => new(0, 1, 0);
        public readonly float sqrMagnitude => x * x + y * y + z * z;
        public static float Distance(Vector3 a, Vector3 b) => MathF.Sqrt((a - b).sqrMagnitude);
        public void Normalize()
        {
            float length = MathF.Sqrt(sqrMagnitude);
            if (length > 0) this *= 1f / length;
        }
        public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x+b.x, a.y+b.y, a.z+b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.x-b.x, a.y-b.y, a.z-b.z);
        public static Vector3 operator *(Vector3 a, float b) => new(a.x*b, a.y*b, a.z*b);
    }
    public enum QueryTriggerInteraction { Ignore }
    public static class Physics
    {
        public static bool Covered;
        public static bool Linecast(Vector3 a, Vector3 b, int mask, QueryTriggerInteraction trigger) => Covered;
    }
}
namespace UnityEngine.AI
{
    public enum NavMeshPathStatus { PathComplete, PathPartial, PathInvalid }
    public class NavMeshPath
    {
        private Vector3[] points;
        public int Reads;
        public Vector3[] corners
        {
            get { Reads++; return (Vector3[])points.Clone(); }
            set => points = value;
        }
        public NavMeshPathStatus status;
    }
    public struct NavMeshHit { public Vector3 position; }
    public static class NavMesh
    {
        public const int AllAreas = -1;
        public static Vector3? Bend;
        public static bool Blocked;
        public static readonly List<(Vector3 from, Vector3 to)> Segments = [];
        public static bool SamplePosition(Vector3 at, out NavMeshHit hit, float radius, int mask)
        {
            hit = new() { position = at };
            return true;
        }
        public static bool CalculatePath(Vector3 start, Vector3 end, int mask, NavMeshPath path)
        {
            path.corners = Bend is Vector3 corner ? [start, corner, end] : [start, end];
            path.status = NavMeshPathStatus.PathComplete;
            return true;
        }
        public static bool Raycast(Vector3 a, Vector3 b, out NavMeshHit hit, int mask)
        {
            hit = default;
            Segments.Add((a, b));
            return Blocked;
        }
    }
}
public static class LayersMaskController { public const int HighPolyWithTerrainMask = 1; }
namespace SAIN.SAINComponent.Classes.Mover
{
    public interface IBotPathData
    {
        NavMeshPathStatus PathStatus { get; }
        List<Vector3> PathPoints { get; }
        List<BotPathCorner> PathCorners { get; }
        int CurrentIndex { get; }
    }
    public readonly record struct BotPathCorner(int Index, Vector3 Position);
    public sealed class TestPath : IBotPathData
    {
        public NavMeshPathStatus PathStatus { get; set; }
        public List<Vector3> PathPoints { get; } = [];
        public List<BotPathCorner> PathCorners { get; } = [];
        public int CurrentIndex { get; set; }
        public NavMeshPath Route { get; }
        public TestPath(NavMeshPath route)
        {
            Route = route;
            PathStatus = route.status;
            // Mirror BotPathDataManual.CreatePath. The origin is omitted and PathPoints stays empty.
            Vector3[] corners = route.corners;
            for (int i = 1; i < corners.Length; i++)
                PathCorners.Add(new(i, corners[i]));
        }
    }
}
namespace SAIN.Components
{
    public class TestMover
    {
        public TestPath Current { get; private set; }
        public bool Moving => Current != null;
        public bool WalkToPointByWay(NavMeshPath path, bool walk, float distance, bool crawl)
        {
            Current = new TestPath(path);
            return true;
        }
        public IBotPathData FindTacticalRoute(NavMeshPath path) => ReferenceEquals(Current?.Route, path) ? Current : null;
        public void CancelTacticalRoute(NavMeshPath path)
        {
            if (ReferenceEquals(Current?.Route, path)) Current = null;
        }
    }
}
namespace SAIN.SAINComponent.Classes.Tactics
{
    internal static class DoorEntryClearance
    {
        internal static bool Blocked;
        internal static bool IsMovementClear(object player, Vector3 from, Vector3 to) => !Blocked;
    }
    public partial class DoorTacticClass
    {
        private DoorRecoveryWindow _retreat;
        private int _emergencyDoorId = 52;
        private readonly BotComponent Bot;
        private object Player => Bot;
        private readonly SettingsInput Settings = new();
        private class SettingsInput { internal float EmergencyMaxPath = 8f; }
        internal bool HasReadyWeapon;
        internal bool Active => _recovery != null;
        internal readonly List<string> Observations = [];
        internal DoorTacticClass(BotComponent bot) => Bot = bot;

        // The raid covers the acquisition. Inject that single established condition and exercise
        // the production planner, callback and native decision manager on subsequent ticks.
        internal void BeginRecoveredEpisode()
        {
            _recovery = new RecoveryMove { Enemy = Bot.GoalEnemy, Origin = Bot.Position, Contact = new(0,0,1) };
            _retreat = new DoorRecoveryWindow(Time.time, 3f, .5f);
        }
        internal ECombatDecision ChooseFromExistingEpisode() => PlanRecovery() ? RecoveryDecision : ECombatDecision.None;
        private void Record(string action, int doorId) => Observations.Add(action);
    }
}

namespace SAIN.Helpers
{
    internal static class NavMeshCompat
    {
        public static bool Raycast(Vector3 from, Vector3 to, out NavMeshHit hit, int mask)
            => NavMesh.Raycast(from, to, out hit, mask);
    }
}
