#if SPT5
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

namespace SAIN;

/// <summary>
/// SPT 5.0: managed copies of the game's 4.1 helper extensions that SAIN used.
/// On IL2CPP the game's versions take IL2CPP types (Il2CppSystem.Text.StringBuilder, Il2CppSystem collections),
/// so calls on SAIN's own managed StringBuilders and lists no longer bind to them. Same behaviour as 4.1
/// (decompiled from 4.1 Assembly-CSharp: StringExtensions, EnumerableExtensions, CollectionsExtensions), with
/// Unity calls replaced by plain C# where they were only maths (ColorUtility is an icall).
/// </summary>
public static class ManagedExtensions
{
    public static bool IsNullOrEmpty(this string value)
    {
        return string.IsNullOrEmpty(value);
    }

    public static T PickRandom<T>(this IReadOnlyList<T> options)
    {
        return options[UnityEngine.Random.Range(0, options.Count)];
    }

    public static T PickRandom<T>(this List<T> options)
    {
        return options[UnityEngine.Random.Range(0, options.Count)];
    }

    public static T PickRandom<T>(this T[] options)
    {
        return options[UnityEngine.Random.Range(0, options.Length)];
    }

    public static T PickRandom<T>(this IEnumerable<T> enumerable)
    {
        int index = UnityEngine.Random.Range(0, enumerable.Count());
        return enumerable.ElementAt(index);
    }

    /// <summary>4.1's EnumerableExtensions.Random, as used on dictionaries.</summary>
    public static KeyValuePair<TKey, TValue> Random<TKey, TValue>(this Dictionary<TKey, TValue> source)
    {
        KeyValuePair<TKey, TValue>[] array = source.ToArray();
        return array[UnityEngine.Random.Range(0, array.Length)];
    }

    public static void ExecuteForEach<TKey, TValue>(this IReadOnlyDictionary<TKey, TValue> dictionary, Action<TKey, TValue> action)
    {
        foreach (var (key, value) in dictionary)
        {
            action(key, value);
        }
    }

    public static void ExecuteForEach<T>(this IEnumerable<T> collection, Action<T> action)
    {
        foreach (T item in collection)
        {
            action(item);
        }
    }

    public static void Append(this StringBuilder builder, string text, Color color)
    {
        builder.AppendFormat("<color={0}>{1}</color>", color.GetRichTextColor(), text);
    }

    public static void AppendLine(this StringBuilder builder, string text, Color color)
    {
        builder.AppendFormat("<color={0}>{1}</color>\n", color.GetRichTextColor(), text);
    }

    public static void AppendLabeledValue(
        this StringBuilder builder,
        string label,
        string data,
        Color labelColor,
        Color dataColor,
        bool labelEnabled = true
    )
    {
        builder.AppendLabeledValue(label, data, labelColor.GetRichTextColor(), dataColor.GetRichTextColor(), labelEnabled);
    }

    public static void AppendLabeledValue(
        this StringBuilder builder,
        string label,
        string data,
        string labelColor,
        Color dataColor,
        bool labelEnabled = true
    )
    {
        builder.AppendLabeledValue(label, data, labelColor, dataColor.GetRichTextColor(), labelEnabled);
    }

    public static void AppendLabeledValue(
        this StringBuilder builder,
        string label,
        string data,
        Color labelColor,
        string dataColor,
        bool labelEnabled = true
    )
    {
        builder.AppendLabeledValue(label, data, labelColor.GetRichTextColor(), dataColor, labelEnabled);
    }

    public static void AppendLabeledValue(
        this StringBuilder builder,
        string label,
        string data,
        string labelColor,
        string dataColor,
        bool labelEnabled = true
    )
    {
        if (labelEnabled)
        {
            builder.AppendFormat("<color={0}>{1}:</color>", labelColor, label);
        }
        builder.AppendFormat("<color={0}>{1}</color>\n", dataColor, data);
    }

    /// <summary>4.1's StringExtensions.GetRichTextColor, without the ColorUtility icall.</summary>
    public static string GetRichTextColor(this Color color)
    {
        float r = color.r,
            g = color.g,
            b = color.b,
            a = color.a;
        if (Same(r, g, b, a, 0, 0, 0, 1))
        {
            return "black";
        }
        if (Same(r, g, b, a, 1, 1, 1, 1))
        {
            return "white";
        }
        if (Same(r, g, b, a, 1, 0.92156863f, 0.015686275f, 1))
        {
            return "yellow";
        }
        if (Same(r, g, b, a, 1, 0, 0, 1))
        {
            return "red";
        }
        if (Same(r, g, b, a, 0, 1, 0, 1))
        {
            return "green";
        }
        if (Same(r, g, b, a, 0, 0, 1, 1))
        {
            return "blue";
        }
        if (Same(r, g, b, a, 0, 1, 1, 1))
        {
            return "cyan";
        }
        if (Same(r, g, b, a, 1, 0, 1, 1))
        {
            return "magenta";
        }
        if (Same(r, g, b, a, 0.5f, 0.5f, 0.5f, 1))
        {
            return "gray";
        }
        if (Same(r, g, b, a, 0, 0, 0, 0))
        {
            return "clear";
        }
        return "#" + To255(r).ToString("X2") + To255(g).ToString("X2") + To255(b).ToString("X2");
    }

    // Unity's Color == : squared distance of the 4 components below 9.99999944E-11.
    private static bool Same(float r, float g, float b, float a, float r2, float g2, float b2, float a2)
    {
        float dr = r - r2,
            dg = g - g2,
            db = b - b2,
            da = a - a2;
        return (dr * dr) + (dg * dg) + (db * db) + (da * da) < 9.99999944E-11f;
    }

    // Color -> byte as Unity's Color32 conversion: round(clamp01(c) * 255).
    private static int To255(float value)
    {
        return (int)Math.Round(Math.Clamp(value, 0f, 1f) * 255f, MidpointRounding.ToEven);
    }
}
#endif
