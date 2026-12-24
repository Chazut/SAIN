using System.Reflection;
using Audio.AmbientSubsystem;
using CommonAssets.Scripts.Audio;
using HarmonyLib;
using SAIN.Components;
using SPTushonka.Reflection.Patching;

namespace SAIN.Patches.Hearing;

// The native step, sprint and default movement paths converge here after volume calculation.
// The fake controller is a silent stub and shares its native body with unrelated methods.
public sealed class AiFootstepPlaybackPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(PlayerStepLayerAudioController), nameof(PlayerStepLayerAudioController.Play));
    }

    [PatchPostfix]
    private static void Played(PlayerStepLayerAudioController __instance, EAudioMovementState movementState, float baseStepVolume)
    {
        var player = __instance._player;
        if (player != null && player.IsAI && GameWorldComponent.TryGetPlayerComponent(player, out var source))
        {
            source.SoundController?.CaptureAiMovement(movementState, baseStepVolume);
        }
    }
}
