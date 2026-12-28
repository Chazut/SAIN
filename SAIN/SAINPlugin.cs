global using EFTMath = MyExtensions;
using System;
#if SPT5
using System.Collections.Generic;
#else
using System.IO;
#endif
using BepInEx;
#if SPT5
using BepInEx.Logging;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using BepInEx.Unity.IL2CPP.Configuration;
#else
using SAIN.Burst;
using SAIN.Components;
#endif
using SAIN.Components.BotController;
using SAIN.Editor;
using SAIN.Helpers;
using SAIN.Plugin;
using SAIN.Preset;
using SAIN.Preset.Server;
using SAIN.Preset.Shared;
using SAIN.Preset.Shared.Enums;
using SAIN.Preset.Shared.GlobalSettings.Categories.General;
#if SPT5
using SPTushonka.Reflection.Il2Cpp;
using SPTushonka.Reflection.Patching;
using UnityEngine;
#else
using SAIN.SAINComponent.Classes.Decision;
using SAIN.SAINComponent.Classes.EnemyClasses;
using SAIN.SAINComponent.Classes.Info;
using SAIN.SAINComponent.Classes.Tactics;
using SAIN.SAINComponent.Classes.WeaponFunction;
using SPT.Reflection.Patching;
#endif
using static SAIN.AssemblyInfoClass;

namespace SAIN;

// SPT 5.0: BepInEx 6 IL2CPP plugin. SAIN talks to the server in Load(), so it must load after SPTushonka Core
// (plugins in plugins/<Mod> can otherwise load first).
[BepInPlugin(SAINGUID, SAINName, SAINVersionInfo.SAINVersion)]
#if SPT5
[BepInDependency(SPTGUID, BepInDependency.DependencyFlags.SoftDependency)]
#endif
[BepInDependency(BigBrainGUID, BigBrainVersion)]
[BepInDependency(FikaGUID, BepInDependency.DependencyFlags.SoftDependency)]
[BepInProcess(EscapeFromTarkov)]
[BepInIncompatibility("com.dvize.BushNoESP")]
[BepInIncompatibility("com.dvize.NoGrenadeESP")]
#if SPT5
public partial class SAINPlugin : BasePlugin
#else
public partial class SAINPlugin : BaseUnityPlugin
#endif
{
    private PatchManager _patchManager;
#if SPT5

    internal static new ManualLogSource Log;
#else
    private bool _initialized;

    internal static bool NativeStartupComplete { get; private set; }
#endif

    public static DebugSettings DebugSettings
    {
        get { return LoadedPreset.GlobalSettings.General.Debug; }
    }

    public static bool DebugMode
    {
        get { return DebugSettings.Logs.GlobalDebugMode; }
    }

    public static bool ProfilingMode
    {
        get { return DebugSettings.Logs.GlobalProfilingToggle; }
    }

    public static bool DrawDebugGizmos
    {
        get { return DebugSettings.Gizmos.DrawDebugGizmos; }
    }

    public static PresetEditorDefaults EditorDefaults
    {
        get { return PresetHandler.EditorDefaults; }
    }

    public static ECombatDecision ForceSoloDecision = ECombatDecision.None;

    public static ESquadDecision ForceSquadDecision = ESquadDecision.None;

    public static ESelfActionType ForceSelfDecision = ESelfActionType.None;

#if SPT5
    /// <summary>SPT 5.0 port addition: minimum seconds a soft combat decision is kept (0 = off).</summary>
    public static float CombatDecisionHold = 1.5f;

    /// <summary>SPT 5.0 port addition: sidestep while standing to shoot when a squadmate blocks the shot.</summary>
    public static bool FriendlySidestep = true;

    internal static bool PmcRivalry { get; private set; } = true;
    internal static bool PmcScavHostility { get; private set; } = true;
    internal static bool PmcCultistHostility { get; private set; } = true;
    internal static bool BlackDivisionHostility { get; private set; } = true;
    internal static bool LabsHostility { get; private set; } = true;

    internal static bool NativeStartupComplete { get; private set; }
    private static SAINPlugin _instance;

    public override void Load()
    {
        Log = base.Log;
        _instance = this;
#else
    public void Awake()
    {
#endif
        _startupStep = "patch-manager";
        try
        {
            InitializeClient();
        }
        catch (Exception ex)
        {
            ReportStartup("startup-incomplete", ex.GetBaseException().GetType().Name);
            throw;
        }
    }

#if !SPT5
    private void LoadBurstLibrary()
    {
        EBurstLoadResult result = BurstBootstrap.Load(Path.GetDirectoryName(Info.Location));
        if (result == EBurstLoadResult.Compiled)
        {
            Logger.LogInfo("[SAIN] Burst library loaded");
        }
        else
        {
            Logger.LogWarning($"[SAIN] Burst jobs will run as managed code: {result}");
        }
    }

#endif
    private void InitializeClient()
    {
#if SPT5
        _patchManager = new(this, false);
#else
        _startupStep = "burst-library";
        LoadBurstLibrary();
        _startupStep = "patch-manager";
        _patchManager = new(this, true);
#endif

        _startupStep = "presets";
#if SPT5
        if (!PresetHandler.Init() || !EFTCoreSettings.Load())
        {
            Log.LogError(
#else
        bool loaded = PresetHandler.Init();
        if (loaded)
        {
            _startupStep = "core-settings";
            loaded = EFTCoreSettings.Load();
        }

        if (!loaded)
        {
            Logger.LogError(
#endif
                "[SAIN] Startup aborted: could not load the presets and core overrides from the SAIN server mod, re-install SAIN correctly and restart."
            );

            ReportStartup("startup-incomplete", "Configuration unavailable");
            return;
        }

#if SPT5
        // Every SAIN MonoBehaviour must exist in IL2CPP before the first AddComponent (in raid).
        // Registering runs each type's static constructor, and some read the loaded preset, so this comes after the preset load.
        _startupStep = "il2cpp-injection";
        Il2CppInjection.RegisterAll(typeof(SAINPlugin).Assembly, Log);
#else
        _startupStep = "bot-exclusions";
#endif
        BotSpawnController.LoadExclusionList();
        _startupStep = "patches";
#if SPT5
        bool BindHostility(string key, string description) =>
            Config.Bind("Combat", key, true, description + " Disable to use the spawner's rules. Restart required.").Value;

        PmcRivalry = BindHostility("Hostile PMC Groups", "Make separate PMC groups enemies, even within the same faction.");
        PmcScavHostility = BindHostility("PMC and Scav Hostility", "Make PMC bots and regular Scavs, including sniper Scavs, enemies of each other.");
        PmcCultistHostility = BindHostility("PMC and Cultist Hostility", "Make PMC bots and ordinary Cultist priests and warriors enemies of each other.");
        BlackDivisionHostility = BindHostility("Black Division Hostility", "Make Black Division bots and both PMC and Scav bots enemies of each other outside scripted locations.");
        LabsHostility = BindHostility("Labs Scourge Hostility", "On Labs, make Scourge and his guards enemies of Raiders and the Labs Black Division in both directions.");
        EnablePatches();

        bool logPatchHits = Config
            .Bind("Debug", "Log Patch Hits", false, "Log the first call of each patched game method (finds patches that never fire on IL2CPP).")
            .Value;
        if (logPatchHits)
        {
            PatchHitLogger.Install(Log, typeof(SAINPlugin).Assembly);
        }

        // SPT 5.0 port addition: stop combat decisions flipping every second (bots spinning on the spot).
        CombatDecisionHold = Config
            .Bind(
                "Combat",
                "Decision Hold Seconds",
                1.5f,
                "Keep a movement decision (seek cover, search, shift cover, move to engage) at least this long before re-deciding. Reloading, a visible enemy to shoot, grenades, healing and squad orders still switch at once. 0 = off (upstream behaviour)."
            )
            .Value;
        FriendlySidestep = Config
            .Bind(
                "Combat",
                "Sidestep When A Friend Blocks",
                true,
                "While standing to shoot, step sideways (away from the squadmate) when a squadmate has blocked the line of fire for most of a second."
            )
            .Value;

#else
        _patchManager.EnablePatches();
#endif
        _startupStep = "brain-layers";
        BigBrainHandler.Init();
#if SPT5

        // BasePlugin has no Update(); the per-frame work runs on an injected MonoBehaviour.
        AddComponent<SAINPluginUpdater>();
#else
        _initialized = true;
        _startupStep = "complete";
#endif
    }

    public static SAINPresetClass LoadedPreset
    {
        get { return PresetHandler.LoadedPreset; }
    }

#if SPT5
    internal static void StartClient()
    {
        _instance.BindWebUiShortcut();
        NativeStartupComplete = true;
        _instance._startupStep = "complete";
#else
    public void Update()
    {
        UpdateWebUiShortcut();
        PresetSyncWebSocket.Resync();

        ModDetection.ManualUpdate();
        DebugGizmos.ManualUpdate();
    }

    public void Start()
    {
        // All plugin instances now exist. A consumer querying us from its Awake must
        // not freeze optional-provider discovery while BepInEx is still loading mods.
        BindWebUiShortcut();
        NativeStartupComplete = _initialized;
#endif
        string provider = Interop.SAINExternal.GetTacticalProvider();
#if SPT5
        if (provider == "native")
#else
        if (NativeStartupComplete && provider == "native")
#endif
        {
            Interop.GasIntegration.Start();
        }
#if SPT5
        Log.LogInfo($"[SAIN] Tactical provider: {provider}, module {typeof(SAINPlugin).Module.ModuleVersionId}");
        _instance.ReportStartup(provider, null);
    }

    internal static void CheckWebUiShortcut() => _instance.UpdateWebUiShortcut();

    internal static void StopClient()
#else

        Logger.LogInfo($"[SAIN] Tactical provider: {provider}, module {typeof(SAINPlugin).Module.ModuleVersionId}");
        ReportStartup(provider, null);
        if (NativeStartupComplete)
        {
            StartCoroutine(
                ClientWarmup.Prepare(
                    [
                        typeof(BotComponent),
                        typeof(SAINBotInfoClass),
                        typeof(BotWeaponInfoClass),
                        typeof(BotLightController),
                        typeof(Enemy),
                        typeof(SAINEnemyController),
                        typeof(EnemyVisionClass),
                        typeof(BotDecisionManager),
                        typeof(Patches.Vision.VisionSpeedPatch),
                        typeof(Patches.GameWorld.ActivateBotComponentPatch),
                        typeof(VisionRaycastJob),
                        typeof(Patches.Shoot.RateOfFire.BotShootPatch),
                        typeof(Layers.BotAction),
                        typeof(SAINComponent.Classes.Mover.SAINMoverClass),
                        typeof(ContactManeuvers),
                        typeof(SelfActionDecisionClass),
                        typeof(SquadDecisionClass),
                        typeof(Layers.AfterContactRecovery),
                        typeof(Components.Extract.ExtractPositionFinder),
                        typeof(Components.CoverFinder.CoverFinderComponent),
                        typeof(EnemyDecisionClass),
                        typeof(CombatRanking),
                        typeof(CombatUtilityScores),
                        typeof(SquadCombatClass),
                        typeof(DoorTacticClass),
                    ],
                    ex => Logger.LogWarning("SAIN will compile remaining methods on first use. " + ex.Message)
                )
            );
        }
    }

    public void OnDestroy()
#endif
    {
        Interop.GasIntegration.Stop();
        NativeStartupComplete = false;
        PresetSyncWebSocket.Instance?.Close();
    }
#if SPT5

    /// <summary>
    /// SPT 5.0 port check: patches are enabled one by one (same set PatchManager's auto-patch would pick), so single
    /// patches can be switched off from the config while finding ones that break the IL2CPP game.
    /// </summary>
    private void EnablePatches()
    {
        bool enable = Config.Bind("Debug", "Enable Patches", true, "Turn off to load SAIN with no game patches (port testing).").Value;
        string disabledList = Config
            .Bind("Debug", "Disabled Patches", "", "Comma-separated patch class names to skip, e.g. GrenadeCollisionPatch,DisableGrenadesPatch")
            .Value;
        if (Config.Bind("Debug", "Write Native Map", false, "Write every native method address to SAIN-native-map.txt (names native crash addresses).").Value)
        {
            PatchDiagnostics.MapPath = System.IO.Path.Combine(BepInEx.Paths.BepInExRootPath, "SAIN-native-map.txt");
        }
        bool skipShared = Config
            .Bind(
                "Debug",
                "Skip Shared-Code Targets",
                true,
                "Never patch a game method whose native code is shared with other methods (IL2CPP folds identical functions; patching one patches all of them and crashed the game)."
            )
            .Value;
        var disabled = new HashSet<string>(
            disabledList.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
            StringComparer.OrdinalIgnoreCase
        );

        var patches = new List<ModulePatch>();
        foreach (Type type in typeof(SAINPlugin).Assembly.GetTypes())
        {
            if (type.IsAbstract || !typeof(ModulePatch).IsAssignableFrom(type) || type.IsDefined(typeof(IgnoreAutoPatchAttribute), false))
            {
                continue;
            }
            try
            {
                patches.Add((ModulePatch)Activator.CreateInstance(type));
            }
            catch (Exception ex)
            {
                Log.LogError($"[SAIN] could not create patch {type.Name}: {ex.InnerException?.Message ?? ex.Message}");
            }
        }

        // Patches whose target shares native code with other methods. If the check itself fails, patch nothing:
        // a folded target can crash the game, so guessing is worse than running without SAIN's patches.
        var shared = new Dictionary<ModulePatch, PatchDiagnostics.Target>();
        bool checkFailed = false;
        try
        {
            foreach (PatchDiagnostics.Target t in PatchDiagnostics.Analyze(Log, patches))
            {
                if (t.SharedWith > 0)
                {
                    shared[t.Patch] = t;
                }
            }
        }
        catch (Exception ex)
        {
            checkFailed = true;
            Log.LogError($"[SAIN] shared-code check failed, no patches enabled: {ex}");
        }

        int enabled = 0;
        foreach (ModulePatch patch in patches)
        {
            string name = patch.GetType().Name;
            if (!enable || disabled.Contains(name))
            {
                Log.LogInfo($"[SAIN] patch skipped (config): {name}");
                continue;
            }
            if (skipShared && (checkFailed || (shared.ContainsKey(patch) && !SharedCodeAllowed(patch, shared[patch].SharedWith))))
            {
                string why = checkFailed ? "shared-code check failed" : $"target shares native code with {shared[patch].SharedWith} other methods";
                Log.LogWarning($"[SAIN] patch skipped ({why}): {name}");
                continue;
            }
            try
            {
                _patchManager.EnablePatch(patch);
                enabled++;
            }
            catch (Exception ex)
            {
                Log.LogError($"[SAIN] patch failed: {name}: {ex.InnerException?.Message ?? ex.Message}");
            }
        }
        Log.LogInfo($"[SAIN] enabled {enabled}/{patches.Count} patches");
    }

    // SPT 5.0: a patch marked [SharedCodeSafe(n)] may go on a target folded with up to n other methods (see the attribute).
    private static bool SharedCodeAllowed(ModulePatch patch, int sharedWith)
    {
        var safe = (SharedCodeSafeAttribute)Attribute.GetCustomAttribute(patch.GetType(), typeof(SharedCodeSafeAttribute), false);
        if (safe == null || sharedWith > safe.MaxShared)
        {
            return false;
        }
        Log.LogInfo($"[SAIN] patch on shared code allowed ({sharedWith} other methods, handled in the patch): {patch.GetType().Name}");
        return true;
    }
}

/// <summary>
/// SPT 5.0: hosts what BaseUnityPlugin.Update/OnDestroy did in 4.1.
/// The in-game F6 editor (IMGUI) is not part of the 5.0 port; edit presets in the server's web page instead.
/// </summary>
public class SAINPluginUpdater : MonoBehaviour
{
    public SAINPluginUpdater(IntPtr pointer)
        : base(pointer) { }

    private void Update()
    {
        SAINEnableClass.Frame++;
        PresetSyncWebSocket.Resync();
        ModDetection.ManualUpdate();
        // SPT 5.0: the GameWorld hook target is inlined on IL2CPP; this inits SAIN once per new GameWorld instead.
        SAIN.Patches.GameWorld.AddGameWorldPatch.Poll();
        SAINPlugin.CheckWebUiShortcut();
        DebugGizmos.ManualUpdate();
    }

    private void Start() => SAINPlugin.StartClient();

    private void OnDestroy() => SAINPlugin.StopClient();
}
#else
}
#endif
