using System.Collections.Generic;
using System.Linq;
using DrakiaXYZ.BigBrain.Brains;
using EFT;

namespace SAIN.Plugin;

internal static class BrainLayerRules
{
    // BigBrain scans its whole exclusion list for duplicates on each edit. Keep a group together
    // and skip unchanged rules, including when a custom preset is resynced on the first frame.
    internal static void SetExcluded(string layer, List<string> brains, List<WildSpawnType> roles, bool excluded)
    {
        if (brains.Count == 0 || roles.Count == 0)
        {
            return;
        }

        var matches = BrainManager.ExcludeLayersReadOnly
            .Where(rule => rule.excludeLayerName == layer
                && rule.ExcludeLayerBrains.Any(brains.Contains)
                && rule.ExcludeLayerRoles.Any(roles.Contains))
            .ToList();

        if (matches.Count == 0)
        {
            if (excluded)
            {
                BrainManager.RemoveLayer(layer, brains, roles);
            }
            return;
        }

        if (!excluded)
        {
            BrainManager.RestoreLayer(layer, brains, roles);
            // BigBrain can drop a whole rule when both dimensions overlap only partially.
            // Keep the other brains and roles covered, including rules registered by other mods.
            foreach (var rule in matches)
            {
                var otherBrains = rule.ExcludeLayerBrains.Except(brains).ToList();
                var otherRoles = rule.ExcludeLayerRoles.Except(roles).ToList();
                if (otherBrains.Count > 0)
                {
                    SetExcluded(layer, otherBrains, rule.ExcludeLayerRoles.ToList(), true);
                }
                if (otherRoles.Count > 0)
                {
                    SetExcluded(layer, rule.ExcludeLayerBrains.Intersect(brains).ToList(), otherRoles, true);
                }
            }
            return;
        }

        // A single covered brain/role pair can make BigBrain ignore an entire request (#85).
        // Submit only uncovered pairs. Usually all brains are new, or all are already covered.
        List<string> uncovered = [];
        foreach (string brain in brains)
        {
            var covered = matches.Where(rule => rule.ExcludeLayerBrains.Contains(brain)).SelectMany(rule => rule.ExcludeLayerRoles);
            var missing = roles.Except(covered).ToList();
            if (missing.Count == roles.Count)
            {
                uncovered.Add(brain);
            }
            else if (missing.Count > 0)
            {
                BrainManager.RemoveLayer(layer, [brain], missing);
            }
        }

        if (uncovered.Count > 0)
        {
            BrainManager.RemoveLayer(layer, uncovered, roles);
        }
    }
}
