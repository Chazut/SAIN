#if SPT5
using UnityEngine;

namespace SAIN.Editor;

/// <summary>
/// SPT 5.0: SAIN's own tooltip tracking. On this build the engine's mouse tooltip (what GUI.tooltip returns) is never
/// cleared, and setting GUI.tooltip does not clear it, so the last tooltip stayed stuck to the cursor. Each control with
/// a tooltip reports its rect on repaint; the tooltip shows only while the mouse is over that control.
/// </summary>
internal static class Tooltips
{
    public static string Current = string.Empty;

    /// <summary>Call at the start of the window: a repaint starts with no tooltip.</summary>
    public static void BeginWindow()
    {
        if (Event.current.type == EventType.Repaint)
        {
            Current = string.Empty;
        }
    }

    /// <summary>A control drawn at a rect (GUI.*).</summary>
    public static void Check(Rect rect, GUIContent content)
    {
        if (content == null || Event.current.type != EventType.Repaint)
        {
            return;
        }
        string tooltip = content.tooltip;
        if (!string.IsNullOrEmpty(tooltip) && rect.Contains(Event.current.mousePosition))
        {
            Current = tooltip;
        }
    }

    /// <summary>A control just drawn with GUILayout.</summary>
    public static void CheckLast(GUIContent content)
    {
        if (content == null || Event.current.type != EventType.Repaint || string.IsNullOrEmpty(content.tooltip))
        {
            return;
        }
        Check(GUILayoutUtility.GetLastRect(), content);
    }
}
#endif
