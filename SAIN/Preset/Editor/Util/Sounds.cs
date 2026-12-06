using System;
using Comfort.Common;
using EFT.UI;
using UnityEngine;

namespace SAIN.Editor;

internal class Sounds
{
    // SPT 5.0: the 4.1 private fields (_UISounds, audioSource_0) are gone on the IL2CPP build, and reading them threw
    // inside the editor's click handlers, which cancelled the click. Use the game's public PlayUISound instead (volume
    // is the game's UI volume). A sound must never break the editor: on any error, sounds switch off for the session.
    private static bool _broken;

    public static void PlaySound(EUISoundType soundType, float volume = 1f)
    {
        if (_broken || SoundLimiter >= Time.time)
        {
            return;
        }
        SoundLimiter = Time.time + 0.05f;
        try
        {
            Singleton<GUISounds>.Instance?.PlayUISound(soundType);
        }
        catch (Exception ex)
        {
            _broken = true;
            SAINPlugin.Log.LogWarning($"[SAIN] F6 editor sounds off: {ex.Message}");
        }
    }

    private static float SoundLimiter;
}
