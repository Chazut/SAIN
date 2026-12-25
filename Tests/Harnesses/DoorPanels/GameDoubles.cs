#if SPT5
using ColliderBuffer = Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<UnityEngine.Collider>;
using ColliderList = Il2CppSystem.Collections.Generic.List<UnityEngine.Collider>;
#else
using ColliderBuffer = UnityEngine.Collider[];
using ColliderList = System.Collections.Generic.List<UnityEngine.Collider>;
#endif

namespace UnityEngine
{
    public struct Vector3(float x, float y, float z)
    {
        public float x = x, y = y, z = z;
        public float sqrMagnitude => x*x + y*y + z*z;
        public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.x-b.x,a.y-b.y,a.z-b.z);
        public static float Distance(Vector3 a, Vector3 b) => MathF.Sqrt((a-b).sqrMagnitude);
        public static Vector3 up => new(0, 1, 0);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x+b.x,a.y+b.y,a.z+b.z);
        public static Vector3 operator *(Vector3 a, float b) => new(a.x*b,a.y*b,a.z*b);
    }
    public class Collider
    {
        public EFT.Interactive.Door Parent;
        public Vector3 Root, Tip;
        public bool enabled = true, isTrigger;
        public GameObject gameObject = new();
        public Bounds bounds => new() { min = Root };
        public T GetComponentInParent<T>() where T : class => Parent as T;
    }
    public class GameObject { public bool activeInHierarchy = true; public int layer; }
    public struct Bounds
    {
        public Vector3 min;
        public Vector3 ClosestPoint(Vector3 p) => new(min.x,Math.Clamp(p.y,min.y,min.y+2),min.z);
    }
    public static class LayerMask { public static int GetMask(params string[] _) => 1; }
    public enum QueryTriggerInteraction { Ignore }
#if SPT5
    public class UnityException : Il2CppInterop.Runtime.Il2CppException { }
#else
    public class UnityException : Exception { }
#endif
    public static class Physics
    {
        public static List<Collider> World = [];
        public static Collider[] Buffer;
        public static bool Unavailable;
        public static int OverlapSphereNonAlloc(Vector3 p,float radius, ColliderBuffer results,int mask,QueryTriggerInteraction trigger)
            => OverlapCapsuleNonAlloc(p,p,radius,results,mask,trigger);
        public static int OverlapCapsuleNonAlloc(Vector3 a, Vector3 b, float radius, ColliderBuffer results,
            int mask, QueryTriggerInteraction triggers)
        {
#if SPT5
            Buffer = results.Buffer;
#else
            Buffer = results;
#endif
            if (Unavailable) throw new UnityException();
            int count = 0;
            foreach (var panel in World)
            {
                if (!panel.enabled || panel.isTrigger || !panel.gameObject.activeInHierarchy ||
                    panel.Root.y > b.y + radius || panel.Root.y + 2 < a.y - radius) continue;
                var line = new System.Numerics.Vector2(panel.Tip.x - panel.Root.x, panel.Tip.z - panel.Root.z);
                var offset = new System.Numerics.Vector2(a.x - panel.Root.x, a.z - panel.Root.z);
                float fraction = line.LengthSquared() == 0 ? 0 : Math.Clamp(
                    System.Numerics.Vector2.Dot(offset, line) / line.LengthSquared(), 0, 1);
                if ((offset - line * fraction).Length() > radius) continue;
                results[count++] = panel;
                if (count == results.Length) break;
            }
            return count;
        }
    }
}
namespace EFT.Interactive
{
    public class Door
    {
        public List<UnityEngine.Collider> CollisionColliders = [], Children = [];
        public void GetComponentsInChildren(bool inactive, ColliderList found)
        {
            found.Clear();
            foreach (var child in Children) if (inactive || child.gameObject.activeInHierarchy) found.Add(child);
        }
    }
}
public class LayersMaskController { public static int DoorLayer=1; public static int PlayerStaticCollisionsMask = 1; }
namespace SAIN
{
    public static class SAINPlugin { public static Preset LoadedPreset = new(); }
    public class Preset { public Global GlobalSettings = new(); }
    public class Global { public General General = new(); }
    public class General { public Doors Doors = new(); }
    public class Doors { public bool CheckLiveDoorPanels = true; public float DoorPanelClearance = .55f; }
}
