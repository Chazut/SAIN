using System.Reflection;
using EFT;
using EFT.Ballistics;
using EFT.InventoryLogic;
using HarmonyLib;
using SAIN.Components;
#if SPT5
using Comfort.Common;
using SPTushonka.Reflection.Patching;
#else
using SPT.Reflection.Patching;
#endif

namespace SAIN.Patches.BotHearing;

/// <summary>
/// This patch enables registering shots in the game world, allowing bots to track if bullets flew by them
/// SPT 5.0: 4.1 hooked FirearmController.RegisterShot, which is an empty method on 1.3.5 (the game's shared empty
/// function, folded with ~9900 others), so it can't be patched. Every bullet is now made by
/// BallisticsCalculator.CreateShot (CallerCount 6), which carries the shooter's raid id and the weapon. Shots whose
/// item isn't a Weapon (grenade fragments) are left out, as 4.1 only registered fired rounds.
/// </summary>
public class RegisterShotPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
#if SPT5
        return AccessTools.Method(typeof(BallisticsCalculator), nameof(BallisticsCalculator.CreateShot));
    }

    [PatchPostfix]
    public static void PatchPostfix(Shot __result, int playerRaidId, Item weapon)
    {
        GameWorldComponent component = GameWorldComponent.Instance;
        if (__result == null || component == null || weapon?.TryCast<Weapon>() == null)
        {
            return;
        }
        Player player = Singleton<EFT.GameWorld>.Instance?.GetAlivePlayerByRaidID(playerRaidId);
        if (player != null)
        {
            component.RegisterShot(player, __result, weapon);
        }
    }
}
#else
        return AccessTools.Method(typeof(Player.FirearmController), nameof(Player.FirearmController.RegisterShot));
    }

    [PatchPrefix]
    public static void PatchPrefix(Player ____player, Item weapon, Shot shot)
    {
        GameWorldComponent.Instance?.RegisterShot(____player, shot, weapon);
    }
}
#endif
