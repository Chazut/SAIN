using System.Reflection;
using EFT;
using EFT.Interactive;
using HarmonyLib;
using SAIN.Components;
using SAIN.Preset.Shared.Enums;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace SAIN.Patches.BotHearing;

// This set of patches are all for allowing bots to hear various sounds
// If they are in this file they have all been tested on Fika and work as intended for both host and clients
// As well as just working on base SPT

public class TreeSoundPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(TreeInteractive), nameof(TreeInteractive.PlaySoundBank));
    }

    // SPT 5.0: PlaySoundBank is now (soundPosition, BushSoundState state, effectiveRolloff, forceStereo); the player
    // moved into the state. Private fields are properties, so _soundBank is read from __instance (no ____ params).
    [PatchPostfix]
    public static void Patch(TreeInteractive __instance, Vector3 soundPosition, TreeInteractive.BushSoundState state)
    {
        IObserverToPlayerBridge player = state?.Player;
        if (player?.iPlayer != null)
        {
            float baseRange = 50f;

            SoundBank soundBank = __instance._soundBank;
            if (soundBank != null)
            {
                baseRange = soundBank.Rolloff * player.SoundRadius * 0.8f;
            }

            BotManagerComponent.Instance?.BotHearing.PlayAISound(
                player.iPlayer.ProfileId,
                SAINSoundType.Bush,
                soundPosition,
                baseRange,
                1f
            );
        }
    }
}

public class DoorSoundPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(Door), nameof(Door.Interact), [typeof(InteractionResult)]);
    }

    [PatchPrefix]
    public static void PatchPrefix(Door __instance, InteractionResult interactionResult)
    {
        // SPT 5.0 port: a door opened by code (no InteractingPlayer, e.g. ExpandedNavmesh's padlock doors) threw a
        // NullReferenceException here, and the exception stopped the door from opening at all.
        var player = __instance.InteractingPlayer;
        if (interactionResult == null || player == null)
        {
            return;
        }
        switch (interactionResult.InteractionType)
        {
            case EInteractionType.Open:
                float baseRange = SAINPlugin.LoadedPreset.GlobalSettings.Hearing.DOOR_OPEN_SOUND_RANGE;
                BotManagerComponent.Instance?.BotHearing.PlayAISound(
                    player.ProfileId,
                    SAINSoundType.Door,
                    player.Position,
                    baseRange,
                    1f
                );
                break;
        }
    }
}

public class DoorBreachSoundPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        // SPT 5.0: PlayBreachSound is CallerCount(0) on 1.3.5, inlined into its one 4.1 caller OnBreach (CallerCount 1).
        return AccessTools.Method(typeof(MovementContext), nameof(MovementContext.OnBreach));
    }

    [PatchPrefix]
    public static void PatchPrefix(MovementContext __instance)
    {
        float baseRange = SAINPlugin.LoadedPreset.GlobalSettings.Hearing.DOOR_KICK_SOUND_RANGE;
        BotManagerComponent.Instance?.BotHearing.PlayAISound(__instance._player.ProfileId, SAINSoundType.Door, __instance._player.Position, baseRange, 1f);
    }
}

public class DryShotPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(Player.FirearmController), nameof(Player.FirearmController.DryShot));
    }

    [PatchPrefix]
    public static void PatchPrefix(Player.FirearmController __instance)
    {
        float baseRange = SAINPlugin.LoadedPreset.GlobalSettings.Hearing.BaseSoundRange_DryFire;
        BotManagerComponent.Instance?.BotHearing.PlayAISound(
            __instance._player.ProfileId,
            SAINSoundType.DryFire,
            __instance._player.WeaponRoot.position,
            baseRange,
            1f
        );
    }
}

public class PlaySwitchHeadlightSoundPatch : ModulePatch
{
    // Taken from the Player class, this never changes
    private static Vector3 _speechLocalPosition = new(0f, 1.2f, 0f);

    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(Player.FirearmController), nameof(Player.FirearmController.SetLightsState));
    }

    [PatchPostfix]
    public static void PatchPostfix(ref bool __result, Player.FirearmController __instance)
    {
        if (__result)
        {
            BotManagerComponent.Instance?.BotHearing.PlayAISound(
                __instance._player.ProfileId,
                SAINSoundType.GearSound,
                __instance._player.Position + _speechLocalPosition,
                10f,
                1f
            );
        }
    }
}

public class LootingSoundPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(LootableContainer), nameof(LootableContainer.Interact), [typeof(InteractionResult)]);
    }

    [PatchPostfix]
    public static void PatchPostfix(LootableContainer __instance, InteractionResult interactionResult)
    {
        switch (interactionResult.InteractionType)
        {
            case EInteractionType.Open:
                float baseRange = SAINPlugin.LoadedPreset.GlobalSettings.Hearing.BaseSoundRange_Looting;
                BotManagerComponent.Instance?.BotHearing.PlayAISound(
                    __instance.InteractingPlayer.ProfileId,
                    SAINSoundType.Looting,
                    __instance.InteractingPlayer.Position,
                    baseRange,
                    1f
                );
                break;
        }
    }
}

// SPT 5.0: FirearmController.PlayAimingSound has CallerCount 0 on 1.3.5: its only caller, the IsAiming setter, inlines
// it, so a patch there never fires. The setter itself is a virtual override (reached through the vtable), so hook it
// and play the sound when aiming starts, which is exactly when the inlined PlayAimingSound runs.
public class AimSoundPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.PropertySetter(typeof(Player.FirearmController), nameof(Player.FirearmController.IsAiming));
    }

    [PatchPrefix]
    public static void PatchPrefix(Player.FirearmController __instance, out bool __state)
    {
        __state = __instance.IsAiming;
    }

    [PatchPostfix]
    public static void PatchPostfix(Player.FirearmController __instance, bool __state)
    {
        if (__state || !__instance.IsAiming)
        {
            return;
        }
        float baseRange = SAINPlugin.LoadedPreset.GlobalSettings.Hearing.BaseSoundRange_AimingandGearRattle;
        BotManagerComponent.Instance?.BotHearing.PlayAISound(
            __instance._player.ProfileId,
            SAINSoundType.GearSound,
            __instance._player.Position,
            baseRange,
            __instance.CalculateAimingSoundVolume()
        );
    }
}
