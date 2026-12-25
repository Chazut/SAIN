using Comfort.Common;
using EFT.UI;
using UnityEngine;
#if SPT5
using System;
#else
using HarmonyLib;
#endif

namespace SAIN.Editor;

internal class Sounds
{
#if SPT5
    // SPT 5.0: the 4.1 private fields (_UISounds, audioSource_0) are gone on the IL2CPP build, and reading them threw
    // inside the editor's click handlers, which cancelled the click. Use the game's public PlayUISound instead (volume
    // is the game's UI volume). A sound must never break the editor: on any error, sounds switch off for the session.
    private static bool _broken;
#else
    private static GUISounds GUISounds
    {
        get { return Singleton<GUISounds>.Instance; }
    }

    private static UISoundsWrapper _soundsWrapper;
    private static AudioSource _audioSource;

    private static void getWrapper()
    {
        _soundsWrapper = AccessTools.Field(typeof(GUISounds), "_UISounds").GetValue(GUISounds) as UISoundsWrapper;
        _audioSource = AccessTools.Field(typeof(GUISounds), "audioSource_0").GetValue(GUISounds) as AudioSource;
    }
#endif

    public static void PlaySound(EUISoundType soundType, float volume = 1f)
    {
#if SPT5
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
#else
        volume = Mathf.Clamp(volume, 0f, 1f);
        if (_soundsWrapper == null)
        {
            getWrapper();
        }

        if (SoundLimiter < Time.time)
        {
            SoundLimiter = Time.time + 0.05f;
            playSound(soundType, volume);
        }
    }

    private static void playSound(EUISoundType soundType, float volume)
    {
        if (_soundsWrapper == null || _audioSource == null)
        {
#if DEBUG
            Logger.LogWarning($"null");
#endif
            Singleton<GUISounds>.Instance.PlayUISound(soundType);
        }
        else
        {
            var clip = _soundsWrapper.GetUIClip(soundType);
            if (clip == null)
            {
                return;
            }

            _audioSource.PlayOneShot(clip, volume);
        }
#if DEBUG
        if (SAINPlugin.DebugMode)
        {
            Logger.LogDebug(soundType);
        }
#endif
#endif
    }

    private static float SoundLimiter;
}
