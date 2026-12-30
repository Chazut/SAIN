namespace UnityEngine;

// Keep the scene and cover fixtures independent of installed Unity assemblies.
public record struct Vector3(float x, float y, float z)
{
    public static Vector3 zero => default;
    public static Vector3 forward => new(0, 0, 1);
    public static Vector3 up => new(0, 1, 0);
    public static Vector3 down => -up;
    public static Vector3 back => -forward;
    public static Vector3 right => new(1, 0, 0);
    public static Vector3 left => -right;
    public static float Dot(Vector3 a, Vector3 b) => a.x*b.x + a.y*b.y + a.z*b.z;
    public float sqrMagnitude => x*x + y*y + z*z;
    public float magnitude => MathF.Sqrt(sqrMagnitude);
    public Vector3 normalized => magnitude > 1e-5f ? this / magnitude : zero;
    public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x+b.x, a.y+b.y, a.z+b.z);
    public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.x-b.x, a.y-b.y, a.z-b.z);
    public static Vector3 operator -(Vector3 a) => new(-a.x, -a.y, -a.z);
    public static Vector3 operator *(Vector3 a, float b) => new(a.x*b, a.y*b, a.z*b);
    public static Vector3 operator /(Vector3 a, float b) => new(a.x/b, a.y/b, a.z/b);
    public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a + (b-a)*Math.Clamp(t,0,1);
}

internal static class Mathf
{
    internal const float Deg2Rad = MathF.PI / 180f;
    internal static float Min(float a, float b) => MathF.Min(a, b);
    internal static float Max(float a, float b) => MathF.Max(a, b);
    internal static float Clamp01(float value) => Math.Clamp(value, 0, 1);
    internal static float Clamp(float value, float min, float max) => Math.Clamp(value, min, max);
    internal static float Sqrt(float value) => MathF.Sqrt(value);
    internal static float Cos(float value) => MathF.Cos(value);
}
