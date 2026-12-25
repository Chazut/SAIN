#if SPT5
using System.Reflection;
using Comfort.Common;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using RaidWorld = EFT.GameWorld;

namespace SAIN.Patches.Fixes;

// The scene timer can outlive GameWorld on 48982. Its caller already handles a
// null player, so decline just this lookup when there is no player list to search.
internal sealed class PartisanKarmaWorldPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(typeof(AIPlaceLogicPartisan), nameof(AIPlaceLogicPartisan.PlayerWithWorstKarma));

    [PatchPrefix]
    internal static bool Prefix()
    {
        var world = Singleton<RaidWorld>.Instance;
        return world != null && world.AllAlivePlayersList != null;
    }
}
#endif
