using System;
using System.Reflection;
using EFT;
using HarmonyLib;
using SAIN.Components;
using UnityEngine;
#if SPT5
using Comfort.Common;
using SPTushonka.Reflection.Patching;
#else
using SPT.Reflection.Patching;
#endif

namespace SAIN.Patches.GameWorld;

/// <summary>
/// This patch makes sure that whenever a new game is ran, various required components from SAIN are also initialized
/// SPT 5.0: GameWorldUnityTickListener.Create is inlined into GameWorld.Create on this IL2CPP build (CallerCount 0),
/// so this patch may never fire. <see cref="Poll"/> (called every frame) does the same init once per new GameWorld;
/// <see cref="TryInit"/> runs once per GameWorld whichever path gets there first.
/// </summary>
#if SPT5
// SPT 5.0: not auto-patched. Its target is inlined (never fires); Poll() does the work from SAINPlugin's per-frame update.
[IgnoreAutoPatch]
#endif
public class AddGameWorldPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(GameWorldUnityTickListener), nameof(GameWorldUnityTickListener.Create));
    }

    [PatchPostfix]
    public static void PatchPostfix(GameObject gameObject, EFT.GameWorld gameWorld)
    {
#if SPT5
        TryInit(gameWorld);
    }

    private static EFT.GameWorld _lastWorld;

    /// <summary>Per-frame fallback: init SAIN for a GameWorld the patch did not see.</summary>
    public static void Poll()
    {
        EFT.GameWorld gameWorld = Singleton<EFT.GameWorld>.Instance;
        if (gameWorld == null || gameWorld == _lastWorld)
        {
            return;
        }
        TryInit(gameWorld);
    }

    public static void TryInit(EFT.GameWorld gameWorld)
    {
        if (gameWorld == null || gameWorld == _lastWorld)
        {
            return;
        }
        _lastWorld = gameWorld;

        if (GameIdentity.Cast<HideoutGameWorld>(gameWorld) != null)
#else
        if (gameWorld is HideoutGameWorld)
#endif
        {
            return;
        }

        if (ModDetection.ProjectFikaLoaded && ModDetection.FikaInterop.IsClient())
        {
            Logger.LogInfo("Skipping SAIN gameworld initialization - player is a fika client");
            return;
        }

        try
        {
            if (GameWorldComponent.Instance != null)
            {
                Logger.LogWarning($"Old SAIN Gameworld is not null! Destroying...");
                GameWorldComponent.Instance.DestroyComponent();
            }

            GameWorldComponent gameWorldComponent = gameWorld.gameObject.AddComponent<GameWorldComponent>();
            BotManagerComponent botController = gameWorld.gameObject.AddComponent<BotManagerComponent>();
            gameWorldComponent.Init(gameWorld, botController);
            botController.Activate(gameWorldComponent);
        }
        catch (Exception ex)
        {
            Logger.LogError($" SAIN Init Gameworld Error: {ex}");
        }
    }
}
