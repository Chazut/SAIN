using System.Reflection;
using EFT;
using EFT.Interactive;
using HarmonyLib;
using SAIN.Components;
using SAIN.Preset.Shared.Enums;
using UnityEngine;
#if SPT5
using SPTushonka.Reflection.Patching;
#else
using SPT.Reflection.Patching;
#endif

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
#if SPT5
    public static void Patch(TreeInteractive __instance, Vector3 soundPosition, TreeInteractive.BushSoundState state)
    {
        IObserverToPlayerBridge player = state?.Player;
        if (player?.iPlayer != null)
#else
    public static void Patch(Vector3 soundPosition, BetterSource source, IObserverToPlayerBridge player, SoundBank ____soundBank)
    {
        if (player.iPlayer != null)
#endif
        {
            float baseRange = 50f;

#if SPT5
            SoundBank soundBank = __instance._soundBank;
            if (soundBank != null)
            {
                baseRange = soundBank.Rolloff * player.SoundRadius * 0.8f;
#else
            if (____soundBank != null)
            {
                baseRange = ____soundBank.Rolloff * player.SoundRadius * 0.8f;
#endif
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
        var actor = __instance.InteractingPlayer;
#if SPT5
        if (interactionResult == null || interactionResult.InteractionType != EInteractionType.Open || actor == null)
#else
        if (interactionResult.InteractionType != EInteractionType.Open || actor == null)
#endif
        {
            return;
        }

        float range = SAINPlugin.LoadedPreset.GlobalSettings.Hearing.DOOR_OPEN_SOUND_RANGE;
        BotManagerComponent.Instance?.BotHearing.PlayAISound(actor.ProfileId, SAINSoundType.Door, actor.Position, range, 1f);
    }
}

public class DoorBreachSoundPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
#if SPT5
        // SPT 5.0: PlayBreachSound is CallerCount(0) on 1.3.5, inlined into its one 4.1 caller OnBreach (CallerCount 1).
        return AccessTools.Method(typeof(MovementContext), nameof(MovementContext.OnBreach));
#else
        return AccessTools.Method(typeof(MovementContext), nameof(MovementContext.PlayBreachSound));
#endif
    }

    [PatchPrefix]
#if SPT5
    public static void PatchPrefix(MovementContext __instance)
#else
    public static void PatchPrefix(Player ____player)
#endif
    {
        float baseRange = SAINPlugin.LoadedPreset.GlobalSettings.Hearing.DOOR_KICK_SOUND_RANGE;
#if SPT5
        BotManagerComponent.Instance?.BotHearing.PlayAISound(__instance._player.ProfileId, SAINSoundType.Door, __instance._player.Position, baseRange, 1f);
#else
        BotManagerComponent.Instance?.BotHearing.PlayAISound(____player.ProfileId, SAINSoundType.Door, ____player.Position, baseRange, 1f);
#endif
    }
}

public class DryShotPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(Player.FirearmController), nameof(Player.FirearmController.DryShot));
    }

    [PatchPrefix]
#if SPT5
    public static void PatchPrefix(Player.FirearmController __instance)
#else
    public static void PatchPrefix(Player ____player)
#endif
    {
        float baseRange = SAINPlugin.LoadedPreset.GlobalSettings.Hearing.BaseSoundRange_DryFire;
        BotManagerComponent.Instance?.BotHearing.PlayAISound(
#if SPT5
            __instance._player.ProfileId,
#else
            ____player.ProfileId,
#endif
            SAINSoundType.DryFire,
#if SPT5
            __instance._player.WeaponRoot.position,
#else
            ____player.WeaponRoot.position,
#endif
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
#if SPT5
    public static void PatchPostfix(ref bool __result, Player.FirearmController __instance)
#else
    public static void PatchPostfix(ref bool __result, Player ____player)
#endif
    {
        if (__result)
        {
            BotManagerComponent.Instance?.BotHearing.PlayAISound(
#if SPT5
                __instance._player.ProfileId,
#else
                ____player.ProfileId,
#endif
                SAINSoundType.GearSound,
#if SPT5
                __instance._player.Position + _speechLocalPosition,
#else
                ____player.Position + _speechLocalPosition,
#endif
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
#if SPT5
        return AccessTools.PropertySetter(typeof(Player.FirearmController), nameof(Player.FirearmController.IsAiming));
#else
        return AccessTools.Method(typeof(Player.FirearmController), nameof(Player.FirearmController.PlayAimingSound));
#endif
    }

    [PatchPrefix]
#if SPT5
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
#else
    public static void PatchPrefix(Player.FirearmController __instance, Player ____player)
    {
#endif
        float baseRange = SAINPlugin.LoadedPreset.GlobalSettings.Hearing.BaseSoundRange_AimingandGearRattle;
        BotManagerComponent.Instance?.BotHearing.PlayAISound(
#if SPT5
            __instance._player.ProfileId,
#else
            ____player.ProfileId,
#endif
            SAINSoundType.GearSound,
#if SPT5
            __instance._player.Position,
#else
            ____player.Position,
#endif
            baseRange,
            __instance.CalculateAimingSoundVolume()
        );
    }
}
