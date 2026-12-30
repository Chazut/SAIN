#if SPT5
using System.Reflection;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace SAIN.Patches.Fixes;

// Some maps have a fixed half of a double door: its door component is switched off but still says it can be operated.
// The game's own opener, used by bots SAIN leaves alone, tries it all raid long with an error each time.
internal sealed class SwitchedOffDoorPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(BotDoorOpener), nameof(BotDoorOpener.WantPassTheDoor));
    }

    [PatchPrefix]
    public static bool Patch(NavMeshDoorLink infoStruct, ref bool __result)
    {
        var door = infoStruct?.Door;
        if (door == null || door.enabled)
        {
            return true;
        }

        __result = false;
        return false;
    }
}
#endif
