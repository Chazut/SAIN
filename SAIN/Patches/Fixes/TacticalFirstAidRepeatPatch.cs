using System.Reflection;
using EFT;
using EFT.InventoryLogic;
using HarmonyLib;
using SAIN.SAINComponent.Classes;
#if SPT5
using SPTushonka.Reflection.Patching;
#else
using SPT.Reflection.Patching;
#endif

namespace SAIN.Patches;

public sealed class TacticalFirstAidRepeatPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(Player.MedsController.MedsInHandsOperation), "HaveToContinue");
    }

    [PatchPostfix]
    private static void CheckRepeat(Player.MedsController.MedsInHandsOperation __instance, ref bool __result)
    {
        if (!__result)
        {
            return;
        }

        var controller = __instance._controller;
        var player = controller?._player;
        if (
            player == null
            || !player.IsAI
#if SPT5
            || !GameIdentity.Same(player.HandsController, controller)
            || GameIdentity.Cast<Meds>(controller.Item) is not { } med
            || GameIdentity.Cast<Stimulator>(med) != null
            || !SAINEnableClass.GetSAIN(player, out var bot)
#else
            || player.HandsController != controller
            || controller.Item is not Meds med
            || med is Stimulator
            || !SAINEnableClass.GetSAIN(player.ProfileId, out var bot)
#endif
        )
        {
            return;
        }

        // EFT can tear down the bot's medicine before its last hands callback runs.
        if (
            bot == null
            || bot.BotOwner == null
            || bot.BotOwner.Medecine is not { FirstAid: not null, SurgicalKit: not null, Stimulators: not null } meds
        )
        {
            return;
        }

        // A hit cancelled this treatment, so let EFT finish it. This applies with combat tactics off too.
        if (TacticalFirstAid.Cancelled(meds))
        {
            __result = false;
            return;
        }

        if (!TacticalFirstAid.Scoped(bot) || !meds.FirstAid.Using)
        {
            return;
        }

        // EFT is about to start another treatment. Let the current animation finish if protection was lost.
        if (
            TacticalFirstAid.ImmediateThreat(bot) != null
            || !bot.Cover.CanStartTreatmentHere(bot.AfterContact.TreatmentContact, firstAid: true)
        )
        {
            __result = false;
            return;
        }

        if (__instance._bodyPartQueue.Count != 1)
        {
            return;
        }

        var part = __instance._bodyPartQueue.Peek();
        if (part != EBodyPart.Common)
        {
            __result = TacticalFirstAid.Useful(bot, med, part);
        }
    }
}
