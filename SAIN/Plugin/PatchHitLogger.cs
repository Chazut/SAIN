#if SPT5
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;

namespace SAIN.Plugin;

/// <summary>
/// SPT 5.0 port check: logs the first time the game really calls each method SAIN patches.
///
/// On IL2CPP a Harmony patch only fires when native code calls the method through its real entry point. Methods the
/// C++ compiler inlined into their callers never fire, and the interop's caller data can't always tell (about 20 of
/// SAIN's targets have no recorded native caller). After a raid, any target with no "[SAIN] patch hit" line in the log
/// is a patch that never ran. "[SAIN] patch hits so far" lists what is still missing.
/// </summary>
internal static class PatchHitLogger
{
    private static ManualLogSource _log;
    private static readonly Dictionary<MethodBase, string> _names = new();
    private static readonly HashSet<MethodBase> _hit = new();

    public static void Install(ManualLogSource log, Assembly owner)
    {
        _log = log;
        var harmony = new Harmony("me.sol.sain.patchhits");
        var postfix = new HarmonyMethod(typeof(PatchHitLogger).GetMethod(nameof(Hit), BindingFlags.Static | BindingFlags.NonPublic));

        foreach (MethodBase method in Harmony.GetAllPatchedMethods().ToList())
        {
            HarmonyLib.Patches info = Harmony.GetPatchInfo(method);
            if (info == null)
            {
                continue;
            }
            HarmonyLib.Patch ours = info.Prefixes.Concat(info.Postfixes).Concat(info.Finalizers).FirstOrDefault(p => p.PatchMethod.DeclaringType?.Assembly == owner);
            if (ours == null)
            {
                continue;
            }
            _names[method] = $"{ours.PatchMethod.DeclaringType.Name} -> {method.DeclaringType?.FullName}.{method.Name}";
            try
            {
                harmony.Patch(method, postfix: postfix);
            }
            catch (Exception ex)
            {
                _log.LogWarning($"[SAIN] patch-hit watch could not hook {_names[method]}: {ex.Message}");
                _names.Remove(method);
            }
        }
        _log.LogInfo($"[SAIN] patch-hit watch on {_names.Count} patched methods");
    }

    private static bool _warnedNull;

    private static void Hit(MethodBase __originalMethod)
    {
        if (__originalMethod == null)
        {
            // If IL2CPP Harmony support does not pass __originalMethod, say so once instead of looking like no patch runs.
            if (!_warnedNull)
            {
                _warnedNull = true;
                _log.LogWarning("[SAIN] patch-hit watch: __originalMethod is null here, so hits cannot be told apart");
            }
            return;
        }
        if (!_hit.Add(__originalMethod))
        {
            return;
        }
        _names.TryGetValue(__originalMethod, out string name);
        _log.LogInfo($"[SAIN] patch hit ({_hit.Count}/{_names.Count}): {name ?? __originalMethod.Name}");
        if (_hit.Count % 10 == 0 || _hit.Count == _names.Count)
        {
            LogMissing();
        }
    }

    public static void LogMissing()
    {
        if (_log == null)
        {
            return;
        }
        var missing = _names.Where(kv => !_hit.Contains(kv.Key)).Select(kv => kv.Value).OrderBy(n => n).ToList();
        _log.LogInfo($"[SAIN] patch hits so far: {_hit.Count}/{_names.Count}; not yet hit: {string.Join("; ", missing)}");
    }
}
#endif
