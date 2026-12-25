using System.Text;
using UnityEngine;
using Color = UnityEngine.Color;
#if !SPT5
using System.Collections.Generic;
using EFT;
using EFT.CameraControl;
using SAIN.Editor.Util;
using SAIN.Plugin;
using SAIN.Preset;
using SAIN.Preset.Shared.GlobalSettings.Categories.General;
#endif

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
#if !SPT5
    static DebugGizmos()
    {
        GameWorld.OnDispose += ClearGizmos;
        PresetHandler.OnPresetUpdated += PresetUpdated;
    }

#endif
    public static Color RandomColor
    {
#if SPT5
        get
        {
            Color color = default;
            color.r = RandomFloat;
            color.g = RandomFloat;
            color.b = RandomFloat;
            color.a = 1f;
            return color;
        }
#else
        get { return new(RandomFloat, RandomFloat, RandomFloat); }
#endif
    }

    public static bool DrawGizmos
    {
#if SPT5
        get { return false; }
    }

    public static void ManualUpdate() { }

    public static void OnGUI() { }
#else
        get { return SAINPlugin.DrawDebugGizmos; }
    }

    public static void ManualUpdate()
    {
        float currentTime = Time.time;
        if (_gizmos.Count == 0)
        {
            return;
        }

        for (int i = _gizmos.Count - 1; i >= 0; i--)
        {
            DebugGizmo gizmo = _gizmos[i];
            float expireTime = gizmo.ExpireTime;
            if (expireTime > 0 && expireTime < currentTime)
            {
                if (gizmo.GameObject != null)
                {
                    Object.Destroy(gizmo.GameObject);
                    gizmo.GameObject = null;
                }

                _gizmos.RemoveAt(i);
            }
        }
    }

    public static void OnGUI()
    {
        if (SAINPlugin.DebugSettings.Logs.DrawDebugLabels)
        {
            foreach (DebugGizmo gizmo in _gizmos)
            {
                DebugLabel label = gizmo.Label;
                if (label == null || !label.Enabled)
                {
                    continue;
                }

                string text = label.Text.IsNullOrEmpty() ? label.StringBuilder.ToString() : label.Text;
                OnGUIDrawLabel(label.WorldPos, text, label.Style, label.Scale);
            }
        }
    }
#endif

    public static DebugLabel CreateLabel(Vector3 worldPos, string text, GUIStyle guiStyle = null, float scale = 1f)
    {
#if SPT5
        return new DebugLabel
#else
        DebugLabel obj = new()
#endif
        {
            WorldPos = worldPos,
            Text = text,
            Style = guiStyle,
            Scale = scale,
#if SPT5
            Enabled = false,
        };
    }

    public static void DestroyLabel(DebugLabel obj) { }

    public static void OnGUIDrawLabel(Vector3 worldPos, string text, GUIStyle guiStyle = null, float scale = 1f) { }
#else
        };
        AddGUIObject(obj);
        return obj;
    }

    public static void DestroyLabel(DebugLabel obj)
    {
        for (int i = _gizmos.Count - 1; i >= 0; i--)
        {
            if (_gizmos[i].Label == obj)
            {
                if (_gizmos[i].GameObject != null)
                {
                    Object.Destroy(_gizmos[i].GameObject);
                }

                _gizmos.RemoveAt(i);
                break;
            }
        }
    }

    public static void OnGUIDrawLabel(Vector3 worldPos, string text, GUIStyle guiStyle = null, float scale = 1f)
    {
        if (Camera.main == null)
        {
            return;
        }

        Vector3 screenPos = Camera.main.WorldToScreenPoint(worldPos);
        if (screenPos.z <= 0)
        {
            return;
        }

        if (guiStyle == null)
        {
            if (_defaultStyle == null)
            {
                _defaultStyle = new GUIStyle(GUI.skin.box)
                {
                    alignment = TextAnchor.MiddleLeft,
                    fontSize = 20,
                    margin = new RectOffset(3, 3, 3, 3),
                };
                ApplyToStyle.BackgroundAllStates(null, _defaultStyle);
            }

            guiStyle = _defaultStyle;
        }

        int origFontSize = guiStyle.fontSize;
        if (scale < 1)
        {
            int newFontSize = Mathf.RoundToInt(origFontSize * scale);
            guiStyle.fontSize = newFontSize;
        }

        GUIContent content = new(text);

        float screenScale = GetScreenScale();
        Vector2 guiSize = guiStyle.CalcSize(content);
        float x = (screenPos.x * screenScale) - (guiSize.x / 2);
        float y = Screen.height - ((screenPos.y * screenScale) + guiSize.y);
        Rect rect = new(new Vector2(x, y), guiSize);
        GUI.Label(rect, content, guiStyle);
        guiStyle.fontSize = origFontSize;
    }

    private static float GetScreenScale()
    {
        if (_nextCheckScreenTime < Time.time && CameraManager.Instance.SSAA.isActiveAndEnabled)
        {
            _nextCheckScreenTime = Time.time + 10f;
            _screenScale = (float)CameraManager.Instance.SSAA.GetOutputWidth() / (float)CameraManager.Instance.SSAA.GetInputWidth();
        }

        return _screenScale;
    }
#endif

    public static GameObject DrawSphere(Vector3 position, float size, Color color, float expiretime = -1f, string label = null)
#if !SPT5
    {
        if (DrawGizmos)
        {
            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.GetComponent<Collider>().enabled = false;
            UpdateSphere(sphere, position, size, color);
            AddGizmo(sphere, expiretime, label);
            return sphere;
        }

        return null;
    }

    public static void UpdateSphere(GameObject Sphere, Vector3 position, float size, Color color)
    {
        if (Sphere != null)
        {
            Sphere.GetComponent<Renderer>().material.color = color;
            Sphere.transform.position = new Vector3(position.x, position.y, position.z);
            Sphere.transform.localScale = new Vector3(size, size, size);
        }
    }

    public static GameObject DrawBox(Vector3 position, float length, float height, Color color, float expiretime = -1f)
    {
        if (!DrawGizmos)
#endif
    {
        return null;
    }

#if SPT5
    public static void UpdateSphere(GameObject Sphere, Vector3 position, float size, Color color) { }

    public static GameObject DrawBox(Vector3 position, float length, float height, Color color, float expiretime = -1f)
#else
        if (!SAINPlugin.DebugMode)
#endif
    {
        return null;
    }

#if !SPT5
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);

        box.GetComponent<Renderer>().material.color = color;
        box.GetComponent<Collider>().enabled = false;
        box.transform.position = position;
        box.transform.localScale = new Vector3(length * 2, height * 2, length * 2);
        AddGizmo(box, expiretime);

        return box;
    }

#endif
    public static GameObject DrawBox(Vector3 position, Vector3 size, Color color, float expiretime = -1f)
    {
#if !SPT5
        if (!DrawGizmos)
        {
#endif
        return null;
#if !SPT5
        }

        if (!SAINPlugin.DebugMode)
        {
            return null;
        }

        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);

        box.GetComponent<Renderer>().material.color = color;
        box.GetComponent<Collider>().enabled = false;
        box.transform.position = position;
        box.transform.localScale = size;
        AddGizmo(box, expiretime);

        return box;
#endif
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
#if SPT5
        return null;
#else
        Vector3 endPoint = startPoint + direction.normalized * length;
        return DrawLine(startPoint, endPoint, color, lineWidth, expiretime, taperLine, label);
#endif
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
#if !SPT5
#if DEBUG
        if (DrawGizmos && SAINPlugin.DebugMode)
        {
            GameObject gameObject = new();
            gameObject.transform.position = startPoint;
            SetLineWidth(gameObject, lineWidth, taperLine);
            SetLinePositions(gameObject, startPoint, endPoint);
            SetGizmoColor(gameObject, color);
            AddGizmo(gameObject, expiretime, label);
            return gameObject;
        }
#endif
#endif
        return null;
    }

#if SPT5
    public static void SetLinePositions(GameObject gameObject, params Vector3[] positions) { }

    public static void SetLinePositions(GameObject gameObject, Vector3[] positions, int count) { }

    public static void SetGizmoColor(GameObject gameObject, Color color) { }

    public static void SetLineWidth(GameObject gameObject, float lineWidth, bool taperLine = false) { }

    public static void UpdateLinePosition(Vector3 a, Vector3 b, GameObject gameObject) { }
#else
    public static void SetLinePositions(GameObject gameObject, params Vector3[] positions)
    {
        SetLinePositions(gameObject, positions, positions?.Length ?? 0);
    }

    public static void SetLinePositions(GameObject gameObject, Vector3[] positions, int count)
    {
        if (gameObject != null && positions != null)
        {
            count = Mathf.Min(count, positions.Length);
            if (count > 0)
            {
                LineRenderer lineRenderer = gameObject.GetOrAddComponent<LineRenderer>();
                if (lineRenderer != null)
                {
                    lineRenderer.positionCount = count;
                    for (int i = 0; i < count; i++)
                    {
                        lineRenderer.SetPosition(i, positions[i]);
                    }
                }
            }
        }
    }

    public static void SetGizmoColor(GameObject gameObject, Color color)
    {
        if (gameObject != null && gameObject.TryGetComponent<LineRenderer>(out var linerenderer))
        {
            linerenderer.material.color = color;
            return;
        }

        if (gameObject != null && gameObject.TryGetComponent<Renderer>(out var renderer))
        {
            renderer.material.color = color;
        }
    }

    public static void SetLineWidth(GameObject gameObject, float lineWidth, bool taperLine = false)
    {
        const float MIN_LINE_WIDTH = 0.0025f;
        const float MAX_LINE_WIDTH = 1;
        const float LINE_TAPER_START_COEF = 1.25f;
        const float LINE_TAPER_END_COEF = 0.15f;
        LineRenderer lineRenderer = gameObject?.GetOrAddComponent<LineRenderer>();
        if (lineRenderer != null)
        {
            lineRenderer.startWidth = Mathf.Clamp(
                taperLine ? lineWidth * LINE_TAPER_START_COEF : lineWidth,
                MIN_LINE_WIDTH,
                MAX_LINE_WIDTH
            );
            lineRenderer.endWidth = Mathf.Clamp(taperLine ? lineWidth * LINE_TAPER_END_COEF : lineWidth, MIN_LINE_WIDTH, MAX_LINE_WIDTH);
        }
    }

    public static void UpdateLinePosition(Vector3 a, Vector3 b, GameObject gameObject)
    {
        if (gameObject == null)
        {
            return;
        }

        var lineRenderer = gameObject.GetComponent<LineRenderer>();
        lineRenderer?.SetPosition(0, a);
        lineRenderer?.SetPosition(1, b);
    }

    private static void PresetUpdated(SAINPresetClass preset)
    {
        if (!preset.GlobalSettings.General.Debug.Gizmos.DrawDebugGizmos)
        {
            ClearGizmos();
        }
    }

    private static void AddGizmo(GameObject obj, float expireTime, string label = null)
    {
        DebugGizmo gizmo = new() { GameObject = obj };
        if (label != null)
        {
            gizmo.Label = new() { WorldPos = obj.transform.position, Text = label };
        }

        if (expireTime > 0)
        {
            gizmo.ExpireTime = Time.time + expireTime;
        }

        _gizmos.Add(gizmo);
    }

    private static void AddGUIObject(DebugLabel obj)
    {
        _gizmos.Add(new() { Label = obj });
    }

    private static void ClearGizmos()
    {
        for (int i = 0; i < _gizmos.Count; i++)
        {
            if (_gizmos[i].GameObject != null)
            {
                Object.Destroy(_gizmos[i].GameObject);
            }
        }

        _gizmos.Clear();
    }
#endif

    private static float RandomFloat
    {
#if SPT5
        get { return 0.2f + (float)System.Random.Shared.NextDouble() * 0.8f; }
    }
#else
        get { return Random.Range(0.2f, 1f); }
    }

    private static float _screenScale = 1.0f;
    private static float _nextCheckScreenTime;
    private static GUIStyle _defaultStyle;
    private static readonly List<DebugGizmo> _gizmos = [];
#endif
}
