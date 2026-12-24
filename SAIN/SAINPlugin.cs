global using EFTMath = MyExtensions;
using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using BepInEx.Unity.IL2CPP.Configuration;
using SAIN.Components.BotController;
using SAIN.Editor;
using SAIN.Helpers;
using SAIN.Plugin;
using SAIN.Preset;
using SAIN.Preset.Server;
using SAIN.Preset.Shared;
using SAIN.Preset.Shared.Enums;
using SAIN.Preset.Shared.GlobalSettings.Categories.General;
using SPTushonka.Reflection.Il2Cpp;
using SPTushonka.Reflection.Patching;
using UnityEngine;
using static SAIN.AssemblyInfoClass;

namespace SAIN;

// SPT 5.0: BepInEx 6 IL2CPP plugin. SAIN talks to the server in Load(), so it must load after SPTushonka Core
// (plugins in plugins/<Mod> can otherwise load first).
[BepInPlugin(SAINGUID, SAINName, SAINVersionInfo.SAINVersion)]
[BepInDependency(SPTGUID, BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency(BigBrainGUID, BigBrainVersion)]
[BepInProcess(EscapeFromTarkov)]
[BepInIncompatibility("com.dvize.BushNoESP")]
[BepInIncompatibility("com.dvize.NoGrenadeESP")]
public class SAINPlugin : BasePlugin
{
    private PatchManager _patchManager;

    internal static new ManualLogSource Log;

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

    /// <summary>SPT 5.0 port addition: minimum seconds a soft combat decision is kept (0 = off).</summary>
    public static float CombatDecisionHold = 1.5f;

    /// <summary>SPT 5.0 port addition: sidestep while standing to shoot when a squadmate blocks the shot.</summary>
    public static bool FriendlySidestep = true;

    public override void Load()
    {
        // Unofficial-port notice, on every start, so support channels can see it in shared logs.
        foreach (string line in new[] { "==================================================================", "UNOFFICIAL VERSION OF SAIN DETECTED: FUMS PORT FOR SPT 5.0.", "DO NOT PROVIDE SUPPORT FOR THIS MOD, AND DO NOT REPORT ITS ISSUES TO THE ORIGINAL AUTHOR.", "It is a proof of concept, not an official release, and may not work as intended.", "==================================================================" })
            base.Log.LogWarning(line);
        Log = base.Log;

        _patchManager = new(this, false);

        if (!PresetHandler.Init() || !EFTCoreSettings.Load())
        {
            Log.LogError(
                "[SAIN] Startup aborted: could not load the presets and core overrides from the SAIN server mod, re-install SAIN correctly and restart."
            );

            return;
        }

        // Every SAIN MonoBehaviour must exist in IL2CPP before the first AddComponent (in raid).
        // Registering runs each type's static constructor, and some read the loaded preset, so this comes after the preset load.
        Il2CppInjection.RegisterAll(typeof(SAINPlugin).Assembly, Log);
        BotSpawnController.LoadExclusionList();
        EnablePatches();

        // SPT 5.0 port check: on by default while the port is unproven in game.
        bool logPatchHits = Config
            .Bind("Debug", "Log Patch Hits", true, "Log the first call of each patched game method (finds patches that never fire on IL2CPP).")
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

        BigBrainHandler.Init();
        BindEditorConfigs();

        // BasePlugin has no Update(); the per-frame work runs on an injected MonoBehaviour.
        AddComponent<SAINPluginUpdater>();
    }

    public static SAINPresetClass LoadedPreset
    {
        get { return PresetHandler.LoadedPreset; }
    }

    private void BindEditorConfigs()
    {
        string category = "SAIN Editor";
        OpenEditorButton = Config.Bind(category, "Open Editor", false, "Opens the Editor on press");
        OpenEditorConfigEntry = Config.Bind(
            category,
            "Open Editor Shortcut",
            new KeyboardShortcut(KeyCode.F6),
            "The keyboard shortcut that toggles editor"
        );
    }

    public static ConfigEntry<bool> OpenEditorButton { get; private set; }

    public static ConfigEntry<KeyboardShortcut> OpenEditorConfigEntry { get; private set; }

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
        if (Config.Bind("Debug", "Write Native Map", true, "Write every native method address to SAIN-native-map.txt (names native crash addresses).").Value)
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
        RunEditor(SAINEditor.ManualUpdate);
    }

    private void Start()
    {
        RunEditor(SAINEditor.Init);
    }

    private void LateUpdate()
    {
        RunEditor(SAINEditor.LateUpdate);
    }

    // SPT 5.0: the F6 editor is IMGUI. Unity calls OnGUI on this injected MonoBehaviour as on a Mono one.
    private void OnGUI()
    {
        RunEditor(SAINEditor.OnGUI);
    }

    // An editor error is logged once and closes the editor, so it can never spam the log every frame or break SAIN.
    private static string _lastEditorError;

    private static void RunEditor(Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            string text = ex.ToString();
            if (text != _lastEditorError)
            {
                _lastEditorError = text;
                SAINPlugin.Log.LogError($"[SAIN] F6 editor error: {ex}");
            }
            if (SAINEditor.DisplayingWindow)
            {
                SAINEditor.DisplayingWindow = false;
            }
        }
    }

    private void OnDestroy()
    {
        PresetSyncWebSocket.Instance?.Close();
    }
}
