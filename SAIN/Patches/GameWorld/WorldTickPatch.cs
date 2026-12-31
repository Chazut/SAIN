using System.Reflection;
using HarmonyLib;
using SAIN.Components;
#if SPT5
using SPTushonka.Reflection.Patching;
#else
using SPT.Reflection.Patching;
#endif

namespace SAIN.Patches.GameWorld;

/// <summary>
/// Routes ticks only to the SAIN component owned by the calling game world.
/// </summary>
public class WorldTickPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(EFT.GameWorld), nameof(EFT.GameWorld.DoWorldTick));
    }

    [PatchPostfix]
    public static void Patch(EFT.GameWorld __instance, float dt)
    {
        if (ModDetection.ProjectFikaLoaded && ModDetection.FikaInterop.IsClient())
        {
            return;
        }

        var component = GameWorldComponent.Instance;
        if (component == null)
        {
            return;
        }

        // A hideout or a previous raid can still have a live Unity tick listener.
#if SPT5
        if (!GameIdentity.Same(component.GameWorld, __instance))
#else
        if (!ReferenceEquals(component.GameWorld, __instance))
#endif
        {
            return;
        }

        int frame = UnityEngine.Time.frameCount;
        if (component.LastTickFrame != frame)
        {
            component.LastTickFrame = frame;
            component.FightRecorder?.Frame();
        }
        else if (__instance.UpdateQueue == EFT.EUpdateQueue.Update)
        {
            // Physics may need multiple FixedUpdate steps within one rendered frame.
            return;
        }

        component.WorldTick(dt);
    }
}
