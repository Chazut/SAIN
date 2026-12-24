using System.Reflection;
using EFT;
using HarmonyLib;
using SAIN.Components;
using SAIN.SAINComponent.Classes.Talk;
using SPTushonka.Reflection.Patching;

namespace SAIN.Patches.Talk;

public class PlayerHurtPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(Player), nameof(Player.ApplyHitDebuff));
    }

    [PatchPrefix]
    public static void PatchPrefix(Player __instance, float damage)
    {
        if (__instance?.HealthController?.IsAlive != true || !__instance.IsAI)
        {
            return;
        }

        if (
            SAINPlugin.LoadedPreset.GlobalSettings.Talk.DisableBotTalkPatching
            || BotVoiceFilter.IsMuted(__instance, EPhraseTrigger.OnBeingHurt)
        )
        {
            return;
        }

        if (!SAINEnableClass.GetSAIN(__instance, out BotComponent bot) || !bot.Talk.PlayerInEarshot)
        {
            return;
        }

        if (__instance.MovementContext.PhysicalConditionIs(EPhysicalCondition.OnPainkillers) && damage <= 4f)
        {
            return;
        }

        // SPT 5.0: the importance argument is an Il2CppSystem.Nullable<int> object; null throws, an empty one means "no value".
        __instance.Speaker?.Play(EPhraseTrigger.OnBeingHurt, __instance.HealthStatus, true, new Il2CppSystem.Nullable<int>());
    }
}

public class PlayerTalkPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(Player), nameof(Player.Say));
    }

    [PatchPrefix]
    public static bool PatchPrefix(Player __instance, EPhraseTrigger phrase, ETagStatus mask, bool aggressive)
    {
        if (BotVoiceFilter.IsMuted(__instance, phrase))
        {
            return false;
        }

        switch (phrase)
        {
            case EPhraseTrigger.OnDeath:
            case EPhraseTrigger.OnBeingHurt:
            case EPhraseTrigger.OnAgony:
            case EPhraseTrigger.OnBreath:
                BotManagerComponent.Instance?.BotHearing.PlayerTalked(phrase, mask, __instance);
                return true;

            default:
                break;
        }

        if (__instance.IsAI)
        {
            if (SAINPlugin.LoadedPreset.GlobalSettings.Talk.DisableBotTalkPatching || !SAINEnableClass.GetSAIN(__instance, out _))
            {
                BotManagerComponent.Instance?.BotHearing.PlayerTalked(phrase, mask, __instance);
                return true;
            }

            return false;
        }

        BotManagerComponent.Instance?.BotHearing.PlayerTalked(phrase, mask, __instance);
        return true;
    }
}

public class BotTalkPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BotTalk), nameof(BotTalk.Say));
    }

    [PatchPrefix]
    public static bool PatchPrefix(BotTalk __instance, EPhraseTrigger type)
    {
        if (BotVoiceFilter.IsMuted(__instance._owner?.GetPlayer, type))
        {
            return false;
        }

        if (SAINPlugin.LoadedPreset.GlobalSettings.Talk.DisableBotTalkPatching)
        {
            return true;
        }

        if (__instance._owner?.HealthController?.IsAlive == false)
        {
            return true;
        }

        switch (type)
        {
            case EPhraseTrigger.OnDeath:
            case EPhraseTrigger.OnBeingHurt:
            case EPhraseTrigger.OnAgony:
            case EPhraseTrigger.OnBreath:
                return true;

            default:
                break;
        }
        if (!SAINEnableClass.GetSAIN(__instance._owner, out BotComponent bot))
        {
            return true;
        }

        switch (type)
        {
            case EPhraseTrigger.HandBroken:
            case EPhraseTrigger.LegBroken:
                bot.Talk.GroupSay(type, null, false, 60);
                break;

            default:
                break;
        }

        return false;
    }
}

// Direct, replicated and external-bank audio can all bypass Player.Say.
public class SpeakerPlayPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BaseSpeaker), nameof(BaseSpeaker.Play));
    }

    [PatchPrefix]
    public static bool PatchPrefix(BaseSpeaker __instance, EPhraseTrigger trigger)
    {
        return BotVoiceFilter.AllowPlayback(__instance, trigger);
    }
}

public class SpeakerPlayDirectPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BaseSpeaker), nameof(BaseSpeaker.PlayDirect));
    }

    [PatchPrefix]
    public static bool PatchPrefix(BaseSpeaker __instance, EPhraseTrigger trigger)
    {
        return BotVoiceFilter.AllowPlayback(__instance, trigger);
    }
}

public class SpeakerPlayExternalPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BaseSpeaker), nameof(BaseSpeaker.PlayExternal));
    }

    [PatchPrefix]
    public static bool PatchPrefix(BaseSpeaker __instance, EPhraseTrigger trigger)
    {
        return BotVoiceFilter.AllowPlayback(__instance, trigger);
    }
}

public class BotTalkManualUpdatePatch : ModulePatch
{
    // SPT 5.0: BotTalk.ManualUpdate is inlined into BotOwner.UpdateManual on 1.3.5 (Il2CppInterop: "callers inlined
    // it and call BotTalk.SayFromQuery() instead"). Its whole 4.1 body was SayFromQuery(), so patch that.
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BotTalk), nameof(BotTalk.SayFromQuery));
    }

    [PatchPrefix]
    public static bool PatchPrefix(BotTalk __instance)
    {
        // If handling of bots talking is disabled, let the original method run
        return SAINPlugin.LoadedPreset.GlobalSettings.Talk.DisableBotTalkPatching
            || !SAINEnableClass.GetSAIN(__instance._owner, out _);
    }
}
