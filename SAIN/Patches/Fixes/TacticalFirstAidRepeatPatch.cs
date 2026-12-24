using System.Reflection;
using EFT;
using EFT.InventoryLogic;
using HarmonyLib;
using SAIN.SAINComponent.Classes;
using SPTushonka.Reflection.Patching;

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
            || !GameIdentity.Same(player.HandsController, controller)
            || GameIdentity.Cast<Meds>(controller.Item) is not { } med
            || GameIdentity.Cast<Stimulator>(med) != null
            || !SAINEnableClass.GetSAIN(player, out var bot)
            || !TacticalFirstAid.Scoped(bot)
            || bot.BotOwner.Medecine.FirstAid.Using != true
        )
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
