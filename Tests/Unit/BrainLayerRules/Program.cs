using DrakiaXYZ.BigBrain.Brains;
using EFT;
using SAIN.Plugin;
using static EFT.WildSpawnType;

const string layer = "Pmc";
List<string> bosses = ["BossBully", "BossGluhar", "Killa", "Tagilla"];
List<WildSpawnType> roles = [Boss, Follower, Modded];

static void Check(bool ok, string description)
{
    if (!ok) throw new InvalidOperationException(description);
}

// #93. Cost depends on how many times BigBrain has to rescan all existing rules.
BrainLayerRules.SetExcluded(layer, bosses, roles, true);
Check(BrainManager.Edits == 1, "Register the whole group once");
BrainLayerRules.SetExcluded(layer, bosses, roles, true);
BrainLayerRules.SetExcluded("SAIN Combat", bosses, roles, false);
Check(BrainManager.Edits == 1, "A preset resync with no changes should make no edits");

// #85. One of the mod's brains already has the layer removed for this role.
BrainLayerRules.SetExcluded(layer, ["Killa", "BlackDiv", "VSRF"], [Modded], true);
Check(BrainManager.Edits == 2, "Batch the uncovered brains");
Check(BrainManager.Has("BlackDiv", Modded) && BrainManager.Has("VSRF", Modded), "Modded brains covered");
Check(!BrainManager.Has("BlackDiv", Boss), "Other roles on the same brain left alone");

// Both the role and brain sets overlap. Restoring one pair must leave all others intact.
BrainLayerRules.SetExcluded(layer, ["Killa"], [Modded], false);
Check(!BrainManager.Has("Killa", Modded), "Requested pair restored");
Check(BrainManager.Has("Killa", Boss) && BrainManager.Has("Tagilla", Modded), "Neighbours preserved");
BrainLayerRules.SetExcluded(layer, ["Killa", "BlackDiv"], [Modded, Boss], true);
Check(BrainManager.Has("Killa", Modded) && BrainManager.Has("BlackDiv", Boss), "Different gaps filled on each brain");
BrainLayerRules.SetExcluded(layer, bosses, roles, false);
Check(!bosses.Any(b => roles.Any(r => BrainManager.Has(b, r))), "Whole group returned to vanilla");
Check(BrainManager.Has("BlackDiv", Modded) && BrainManager.Has("VSRF", Modded), "Modded rules still apply");
Console.WriteLine("Brain layer grouping and overlap checks passed.");

namespace EFT
{
    public enum WildSpawnType { Boss, Follower, Modded }
}

namespace DrakiaXYZ.BigBrain.Brains
{
    // Model BigBrain's overlap checks, including dropping a partially matched rule on restore.
    static class BrainManager
    {
        public record Rule(string excludeLayerName, List<string> ExcludeLayerBrains, List<WildSpawnType> ExcludeLayerRoles)
        {
            public bool Overlaps(string name, List<string> brains, List<WildSpawnType> roles) =>
                name == excludeLayerName && brains.Any(ExcludeLayerBrains.Contains) && roles.Any(ExcludeLayerRoles.Contains);
        }

        private static readonly List<Rule> Rules = [];
        public static IReadOnlyList<Rule> ExcludeLayersReadOnly => Rules;
        public static int Edits { get; private set; }

        public static bool Has(string brain, WildSpawnType role) =>
            Rules.Any(r => r.Overlaps("Pmc", [brain], [role]));

        public static void RemoveLayer(string name, List<string> brains, List<WildSpawnType> roles)
        {
            Edits++;
            if (!Rules.Any(r => r.Overlaps(name, brains, roles)))
                Rules.Add(new Rule(name, brains, roles));
        }

        public static void RestoreLayer(string name, List<string> brains, List<WildSpawnType> roles)
        {
            Edits++;
            Rules.RemoveAll(r => r.Overlaps(name, brains, roles));
        }
    }
}
