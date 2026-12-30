#if SPT5
using System;
using System.Collections.Generic;
using DrakiaXYZ.BigBrain.Brains;
using EFT;
using UnityEngine;

namespace SAIN.Plugin;

/// <summary>
/// SPT 5.0 (game 1.3.5): BigBrain removes excluded vanilla layers once, in a postfix on StandartBotBrain.Activate. In the
/// second self-test raid (2026-12-02) a scav's brain still held every layer SAIN excludes (AssaultHaveEnemyExtended
/// active, PushAndSup present but inactive): nothing was removed, most likely because 1.3.5 adds those layers after
/// Activate. This re-applies BigBrain's own exclude list (BrainManager.ExcludeLayersReadOnly) to each SAIN bot's brain,
/// the way BigBrain does it (DeactivateLayer, then remove from _layers): once the bot is active, then every few seconds.
/// Layers taken out here are not in BigBrain's restore list, so toggling a bot type back to vanilla layers in the
/// preset needs a raid restart.
/// </summary>
public static class VanillaLayerPruner
{
    private const float Every = 5f;

    private static int _cachedCount = -1;
    private static readonly Dictionary<string, List<BrainManager.ExcludeLayerInfo>> _byName = new(StringComparer.Ordinal);
    private static bool _failed;

    public static int TotalRemoved { get; private set; }

    internal static void InvalidateCache() => _cachedCount = -1;

    /// <summary>Called from BotComponent.ManualUpdate; does work at most every few seconds per bot.</summary>
    public static void Tick(BotOwner owner, ref float nextTime)
    {
        if (_failed || owner == null || Time.time < nextTime)
        {
            return;
        }
        nextTime = Time.time + Every;
        try
        {
            Prune(owner);
        }
        catch (Exception ex)
        {
            _failed = true;
            SAINPlugin.Log.LogError($"[SAIN] vanilla layer pruner failed and is off for this session: {ex}");
        }
    }

    private static void Prune(BotOwner owner)
    {
        var brain = owner.Brain?.BaseBrain;
        if (brain == null)
        {
            return;
        }
        RebuildIfChanged();
        if (_byName.Count == 0)
        {
            return;
        }

        string brainName = brain.ShortName();
        WildSpawnType role = owner.Profile.Info.Settings.Role;
        var layers = brain._layers;
        List<(int index, string name)> remove = null;
        foreach (int index in layers.Keys)
        {
            string name = layers[index].Name();
            if (name == null || !_byName.TryGetValue(name, out var excludes))
            {
                continue;
            }
            foreach (var ex in excludes)
            {
                if (Contains(ex.ExcludeLayerBrains, brainName) && Contains(ex.ExcludeLayerRoles, role))
                {
                    (remove ??= []).Add((index, name));
                    break;
                }
            }
        }
        if (remove == null)
        {
            return;
        }
        foreach (var (index, name) in remove)
        {
            brain.DeactivateLayer(index);
            layers.Remove(index);
            TotalRemoved++;
            if (TotalRemoved <= 20)
            {
                SAINPlugin.Log.LogInfo($"[SAIN] removed vanilla layer '{name}' from {owner.name} ({brainName}, {role}) after BigBrain missed it");
            }
        }
    }

    private static bool Contains<T>(IReadOnlyList<T> list, T value)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (EqualityComparer<T>.Default.Equals(list[i], value))
            {
                return true;
            }
        }
        return false;
    }

    private static void RebuildIfChanged()
    {
        int count = BrainManager.ExcludedLayerCount;
        if (count == _cachedCount)
        {
            return;
        }
        _cachedCount = count;
        _byName.Clear();
        foreach (var ex in BrainManager.ExcludeLayersReadOnly)
        {
            if (ex?.excludeLayerName == null)
            {
                continue;
            }
            if (!_byName.TryGetValue(ex.excludeLayerName, out var list))
            {
                _byName[ex.excludeLayerName] = list = [];
            }
            list.Add(ex);
        }
    }
}
#endif
