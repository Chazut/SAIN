#if SPT5
using System;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace SAIN.SAINComponent.Classes.Tactics;

internal static class PathCorners
{
    internal static T[] Map<T>(Il2CppStructArray<Vector3> corners, Converter<Vector3, T> convert)
    {
        var mapped = new T[corners.Length];
        for (int i = 0; i < mapped.Length; i++)
        {
            mapped[i] = convert(corners[i]);
        }
        return mapped;
    }
}
#endif
