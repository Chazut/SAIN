using EFT;
using SAIN.Components.PlayerComponentSpace;
using SAIN.Preset.Shared.Enums;
using UnityEngine;
#if SPT5
using SAIN.ManagedJobs;
#else
using Unity.Collections;
using Unity.Jobs;
#endif

namespace SAIN.SAINComponent.Classes.EnemyClasses
{
    public class Enemy
    {
        public bool IsAI;
        public float RealDistance, TimeSinceLastKnownUpdated, VisiblePathPointDistanceToBot, VisiblePathPointDistanceToEnemyLastKnown;
        public (float BotDistanceFromLastKnown, float PathLength) KnownPlaces, Path;
    }
}

namespace EFT.InventoryLogic
{
#if SPT5
    public class ThrowWeap : Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase;
    public class Meds : Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase;
#else
    public class ThrowWeap;
    public class Meds;
#endif
}

namespace EFT
{
    public class Health { public bool IsAlive = true; }
    public class Hands { public object Item; }
    public class Player
    {
        public Health HealthController = new();
        public Hands HandsController;
        public string ProfileId = "target", name = "target";
        public Vector3 Position, LookDirection;
        public MovementContext MovementContext = new();
        public PlayerBones PlayerBones = new();
    }
    public class MovementContext { public Vector3 Velocity; }
    public class BifacialTransform { public Vector3 position, up; }
    public class PlayerBones
    {
        public BifacialTransform Head = new(), Ribcage = new();
        public Dictionary<EBodyPartColliderType, BodyPartCollider> BodyPartCollidersDictionary = new()
        {
            [EBodyPartColliderType.Eyes] = new()
        };
    }
    public enum EBodyPartColliderType { Eyes, HeadCommon }
    public enum EBodyPart { Head }
    public class BodyPartCollider
    {
        public bool Destroyed;
        public static bool operator ==(BodyPartCollider a, BodyPartCollider b) =>
            ReferenceEquals(a, b) || (a is null || a.Destroyed) && (b is null || b.Destroyed);
        public static bool operator !=(BodyPartCollider a, BodyPartCollider b) => !(a == b);
        public override bool Equals(object obj) => ReferenceEquals(this, obj);
        public override int GetHashCode() => base.GetHashCode();
        public EBodyPartColliderType BodyPartColliderType;
        public EBodyPart BodyPartType;
        public Vector3 Center;
    }
}

namespace SAIN
{
    public static class Logger
    {
        public static bool DebugEnabled => false;
        public static void LogDebug(string _) { }
        public static void LogWarning(string _) { }
    }
    public static class SAINPlugin
    {
        public static readonly Preset LoadedPreset = new();
        public class Preset { public Global GlobalSettings = new(); }
        public class Global { public HearingSettings Hearing = new(); }
        public class HearingSettings
        {
            public float BaseSoundRange_GrenadePinDraw = 12f, BaseSoundRange_Healing = 8f, BaseSoundRange_Reload = 15f;
        }
    }
}

namespace SAIN.Components
{
    public static class GameWorldComponent
    {
        public static readonly PlayerComponent Component = new();
        public static bool TryGetPlayerComponent(Player _, out PlayerComponent component)
        {
            component = Component;
            return true;
        }
    }
    public class BotManagerComponent
    {
        public static readonly BotManagerComponent Instance = new();
        public Hearing BotHearing = new();
        public class Hearing
        {
            public List<(SAINSoundType, float)> Played = [];
            public void PlayAISound(string id, SAINSoundType type, Vector3 position, float range, float volume) => Played.Add((type, range));
        }
    }
}

namespace SAIN.Components.PlayerComponentSpace
{
    public class PlayerComponent { public Player Player = new(); public float TimeLastShot; }
}
namespace SAIN.Extensions { }
namespace SAIN.Models.PlayerData
{
    public struct PlayerHeadData { public PlayerHeadData Update(Vector3 head, Vector3 up) => this; }
    public struct PlayerVelocityData { public PlayerVelocityData Update(Vector3 velocity) => this; }
    public struct PlayerNavData { public PlayerNavData Update(Vector3 position, bool isAI) => this; }
    public struct PlayerWeaponData
    {
        public Vector3 WeaponRoot;
        public PlayerWeaponData Update(Vector3 position, Player player) => this;
    }
    public class PlayerDistanceData { public float Distance; }
}
namespace SAIN.Types.Jobs
{
    public static class PathVisionJob
    {
        public static RaycastCommand PathRay(Vector3 origin, Vector3 center, QueryParameters query) => default;
    }
}

namespace UnityEngine
{
    public struct Quaternion
    {
        public static Quaternion Euler(float x, float y, float z) => default;
        public static Vector3 operator *(Quaternion q, Vector3 v) => v;
    }
    public static class Time { public static float time; }
    public struct Vector3
    {
        public float y;
        public static Vector3 up => default;
        public static Vector3 operator +(Vector3 a, Vector3 b) => default;
    }
    public struct QueryParameters;
    public struct RaycastHit { public object collider; }
    public struct RaycastCommand
    {
        public static JobHandle ScheduleBatch(NativeArray<RaycastCommand> commands, NativeArray<RaycastHit> hits, int count) => new(true);
    }
}

#if SPT5
namespace SAIN.ManagedJobs
#else
namespace Unity.Jobs
#endif
{
    public struct JobHandle
    {
        public static bool Pending;
        private readonly bool _scheduled;
        public JobHandle(bool scheduled)
        {
            if (Pending) throw new Exception("Raycast buffers reused before completion.");
            Pending = _scheduled = scheduled;
        }
        public void Complete() { if (_scheduled) Pending = false; }
    }
}

#if SPT5
namespace SAIN.ManagedJobs
#else
namespace Unity.Collections
#endif
{
    public enum Allocator { Persistent }
    public struct NativeArray<T>
    {
        public static int Allocations, Disposals;
        private T[] _items;
        public NativeArray(int count, Allocator allocator)
        {
            Allocations++;
            _items = new T[count];
        }
        public bool IsCreated => _items != null;
        public int Length => _items.Length;
        public T this[int index] { get => _items[index]; set => _items[index] = value; }
        public void Dispose()
        {
            if (JobHandle.Pending) throw new Exception("Freed a buffer still in use by a raycast job.");
            Disposals++;
            _items = null;
        }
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
