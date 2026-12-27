using System.Collections;
using SAIN.SAINComponent.Classes.EnemyClasses;
using UnityEngine;
#if SPT5
using SAIN.ManagedJobs;
#else
using Unity.Collections;
using Unity.Jobs;
#endif

#if SPT5
namespace SAIN.ManagedJobs
#else
namespace Unity.Collections
#endif
{
    public sealed class ReadOnlyAttribute : Attribute;
    public sealed class WriteOnlyAttribute : Attribute;
    public enum Allocator { TempJob }
    public enum NativeArrayOptions { ClearMemory, UninitializedMemory }
    public struct NativeArray<T>(int length, Allocator allocator, NativeArrayOptions options = default)
    {
        private T[] data = new T[length];
        public readonly bool IsCreated => data != null;
        public T this[int index]
        {
            readonly get => data[index];
            set => data[index] = value;
        }
        public void Dispose() => data = null;
    }
}
#if SPT5
namespace SAIN.ManagedJobs
#else
namespace Unity.Jobs
#endif
{
    public interface IJobFor { void Execute(int index); }
    public struct JobHandle
    {
        public static int Completions;
        public void Complete() => Completions++;
    }
}
namespace UnityEngine
{
    public sealed class WaitForSeconds(float seconds)
    {
        public float Seconds { get; } = seconds;
    }

    public struct QueryParameters { public LayerMask layerMask; }
    public readonly record struct RaycastCommand(Vector3 From, Vector3 Direction, QueryParameters Parameters, float Distance)
    {
        public static Collider Result;
        public static readonly List<RaycastCommand> Issued = [];
        public static JobHandle ScheduleBatch(NativeArray<RaycastCommand> commands, NativeArray<RaycastHit> hits, int batch)
        {
            Issued.Add(commands[0]);
            hits[0] = new RaycastHit(Result);
            return default;
        }
    }
    public static class LayersMaskController { public static LayerMask HighPolyWithTerrainMaskAI; }
}
namespace SAIN.Types.Jobs
{
    internal static class PathVisionJob
    {
        internal static RaycastCommand PathRay(Vector3 origin, Vector3 target, QueryParameters query)
        {
            Vector3 delta = target - origin;
            return new RaycastCommand(origin, delta * (1f / delta.magnitude), query, delta.magnitude);
        }
    }
}
namespace EFT
{
    public enum WildSpawnType { assault, pmcBEAR, marksman, bossKilla, assaultGroup }
    public enum GameStatus { Running, Stopping }
}
namespace SAIN.Components
{
    // Keep the real job iterator here. The RaidTimings harness covers the profiling wrapper.
    internal enum RaidPhase { Places }
    internal static class RaidTimings
    {
        internal static IEnumerator Job(IEnumerator job, RaidPhase phase, bool persistent = false) => job;
    }

    public class BotManagerBase(BotManagerComponent controller)
    {
        protected BotManagerComponent BotController => controller;
    }
    public class BotManagerComponent
    {
        public readonly BotSpawnController BotSpawnController = new();
        public readonly BotGame BotGame = new();
        public IEnumerator Routine;
        public void StartCoroutine(IEnumerator routine) => Routine = routine;
    }
    public class BotSpawnController { public readonly List<BotComponent> SAINBots = []; }
    public class BotGame { public GameStatus Status; }
    public class ObserverTransform { public Vector3 EyePosition, Position; }
    public class BotComponent
    {
        public bool BotActive = true;
        public bool SAINLayersActive;
        public Enemy GoalEnemy;
        public readonly BotState Info = new(), BotOwner = new();
        public readonly EnemyController EnemyController = new();
        public readonly ObserverTransform Transform = new();
    }
    public class BotState
    {
        public BotState Profile => this;
        public BotState Memory => this;
        public WildSpawnType WildSpawnType = WildSpawnType.assault;
        public bool IsPlayerScav, IsUnderFire;
    }
    public class EnemyController { public readonly List<Enemy> EnemiesArray = [], KnownEnemies = []; }
}
namespace SAIN.SAINComponent.Classes.EnemyClasses
{
    using SAIN.Components;
    public class Enemy
    {
        public bool EnemyKnown = true;
        public bool IsAI, IsVisible, IsCurrentEnemy, Heard, Seen, IsSniper;
        public readonly EnemyState Vision = new(), EnemyInfo = new();
        public readonly KnownPlaces KnownPlaces = new();
        public readonly ObserverTransform EnemyTransform = new();
    }
    public class EnemyState
    {
        public bool IsVisible;
        public readonly EnemyPartsClass EnemyParts = new(new SAIN.Components.PlayerComponentSpace.PlayerComponent());
    }
    public class KnownPlaces { public EnemyPlace LastKnownPlace, LastHeardPlace, LastSeenPlace, LastSquadHeardPlace, LastSquadSeenPlace; }
    public class EnemyPlace(BotComponent observer, Enemy enemy)
    {
        public Vector3 Position;
        public readonly (BotComponent Owner, Enemy OwnerEnemy) PlaceData = (observer, enemy);
        public readonly List<(float ToBot, float ToEnemy)> DistanceUpdates = [];
        public readonly List<bool> VisibilityUpdates = [];
        public void SetDistances(float toBot, float toEnemy, BotComponent owner) => DistanceUpdates.Add((toBot, toEnemy));
        public void SetVisibilityOfPlace(bool visible, BotComponent owner) => VisibilityUpdates.Add(visible);
    }
}
#if SPT5

namespace SAIN.ManagedJobs
{
    internal static class ManagedRaycast
    {
        public static JobHandle ScheduleBatch(NativeArray<UnityEngine.RaycastCommand> commands, NativeArray<UnityEngine.RaycastHit> hits, int batch)
            => UnityEngine.RaycastCommand.ScheduleBatch(commands, hits, batch);
    }
}
#endif
