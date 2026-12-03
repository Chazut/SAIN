using System.Text;
using UnityEngine;
using Color = UnityEngine.Color;

namespace SAIN.Helpers;

// SPT 5.0 port, v1: debug drawing is compiled out. On this IL2CPP build most of IMGUI is missing (labels drew through
// GUI.Label/GUIStyle), and primitives/LineRenderers per gizmo are not worth the bridge cost while porting.
// This keeps the 4.1 public surface so callers compile unchanged; every draw call returns null and does nothing.
// The 4.1 implementation is in git history (upstream 2d1d9257, SAIN/Helpers/DebugGizmos.cs).

public sealed class DebugLabel
{
    public Vector3 WorldPos;
    public string Text;
    public GUIStyle Style;
    public float Scale = 1;
    public StringBuilder StringBuilder = new();
    public bool Enabled = true;
}

public struct DebugGizmo
{
    public GameObject GameObject;
    public DebugLabel Label;
    public float ExpireTime;
}

public class DebugGizmos
{
    public static Color RandomColor
    {
        get
        {
            Color color = default;
            color.r = RandomFloat;
            color.g = RandomFloat;
            color.b = RandomFloat;
            color.a = 1f;
            return color;
        }
    }

    public static bool DrawGizmos
    {
        get { return false; }
    }

    public static void ManualUpdate() { }

    public static void OnGUI() { }

    public static DebugLabel CreateLabel(Vector3 worldPos, string text, GUIStyle guiStyle = null, float scale = 1f)
    {
        return new DebugLabel
        {
            WorldPos = worldPos,
            Text = text,
            Style = guiStyle,
            Scale = scale,
            Enabled = false,
        };
    }

    public static void DestroyLabel(DebugLabel obj) { }

    public static void OnGUIDrawLabel(Vector3 worldPos, string text, GUIStyle guiStyle = null, float scale = 1f) { }

    public static GameObject DrawSphere(Vector3 position, float size, Color color, float expiretime = -1f, string label = null)
    {
        return null;
    }

    public static void UpdateSphere(GameObject Sphere, Vector3 position, float size, Color color) { }

    public static GameObject DrawBox(Vector3 position, float length, float height, Color color, float expiretime = -1f)
    {
        return null;
    }

    public static GameObject DrawBox(Vector3 position, Vector3 size, Color color, float expiretime = -1f)
    {
        return null;
    }

    public static GameObject Ray(
        Vector3 startPoint,
        Vector3 direction,
        Color color,
        float length = 1f,
        float lineWidth = 0.1f,
        float expiretime = 1f,
        bool taperLine = false,
        string label = null
    )
    {
        return null;
    }

    public static GameObject DrawLine(
        Vector3 startPoint,
        Vector3 endPoint,
        Color color,
        float lineWidth,
        float expiretime = -1,
        bool taperLine = false,
        string label = null
    )
    {
        return null;
    }

    public static void SetLinePositions(GameObject gameObject, params Vector3[] positions) { }

    public static void SetLinePositions(GameObject gameObject, Vector3[] positions, int count) { }

    public static void SetGizmoColor(GameObject gameObject, Color color) { }

    public static void SetLineWidth(GameObject gameObject, float lineWidth, bool taperLine = false) { }

    public static void UpdateLinePosition(Vector3 a, Vector3 b, GameObject gameObject) { }

    private static float RandomFloat
    {
        get { return 0.2f + (float)System.Random.Shared.NextDouble() * 0.8f; }
    }
}
