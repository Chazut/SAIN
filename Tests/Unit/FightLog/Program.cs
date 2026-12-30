using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using SAIN.Components;
using SAIN.Preset.Shared.Models;

static void Check(bool ok, string what)
{
    if (!ok)
        throw new Exception(what);
}

string folder = Path.Combine(Path.GetTempPath(), "sain-fightlog-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(folder);
try
{
    // A scav sees the player, fires, hits the chest and the head, kills.
    var log = new FightLog();
    var a = log.Open("bot-secret-id", "player-secret-id", 10f)!;
    a.Role = "assault";
    a.Enemy = "player";
    a.Distance = 42f;
    a.Seen = 10f;
    FightLog.Shot(a, 11.5f, 40f, true);
    FightLog.Hit(a, 11.6f, 1, 1, 40f);
    FightLog.Hit(a, 11.6f, 3, 1, 35f); // the same shell's other pellet
    FightLog.Shot(a, 12f, 40f, false);
    log.Death("player-secret-id", "bot-secret-id", 12.1f, 0, 2, 90f); // the killing bullet, the game never reports it as a hit first
    Check(a.ShotAfter == 1.5f && a.Shots == 2 && a.Blind == 1 && a.Hits == 2 && a.Parts[0] == 1 && a.Parts[1] == 1 && a.Parts[3] == 1, "counts");
    Check(a.Result == "killed, headshot" && a.End == 12.1f, "kill");
    Check(FightLog.Current(a, 12.2f) == null, "a finished fight is over");

    // Fired at a sound, saw them later: no reaction time.
    var b = log.Open("other", "player-secret-id", 20f)!;
    b.Role = "pmcBEAR";
    b.Enemy = "player";
    FightLog.Shot(b, 20f, 15f, false);
    b.Seen = 22f;
    Check(b.ShotAfter == -1f, "a shot before the sighting is no reaction");
    Check(FightLog.Current(b, 39f) == b && FightLog.Current(b, 41f) == null, "20 s of nothing ends it");
    log.Death("other", "player-secret-id", 25f, 1, 1, 50f);
    Check(b.Result == "bot was killed", "bot killed by its enemy");

    // Bled out: the death carries the last hit again. And a hit reported before the death counts once.
    var bled = log.Open("fifth", "v", 27f)!;
    FightLog.Hit(bled, 27f, 5, 7, 30f);
    log.Death("v", "fifth", 35f, 5, 7, 30f);
    Check(bled.Hits == 1 && bled.Parts[4] == 1 && bled.Result == "killed", "bleeding out isn't another hit");
    var twice = log.Open("sixth", "w", 27f)!;
    FightLog.Hit(twice, 28f, 1, 8, 60f);
    log.Death("w", "sixth", 28f, 1, 8, 60f);
    Check(twice.Hits == 1 && twice.Parts[1] == 1, "the killing bullet counts once");

    // The same pair can meet again after a quiet spell. Only the second encounter was fatal.
    var repeated = new FightLog();
    var missed = repeated.Open("scav", "player", 1f)!;
    FightLog.Shot(missed, 2f, 40f, true);
    var second = FightLog.Current(missed, 31f) ?? repeated.Open("scav", "player", 31f)!;
    FightLog.Shot(second, 32f, 40f, true);
    repeated.Death("player", "scav", 32.1f, 0, 2, 90f);
    Check(missed.Result == "lost" && missed.End == 2f && missed.Hits == 0, "an older miss stays a miss");
    Check(second.Result == "killed, headshot" && second.Hits == 1 && second.Parts[0] == 1, "one fatal hit after reacquisition");
    Check(repeated.Csv().Split("killed, headshot").Length == 2, "one kill in the CSV");

    // Bleeding can finish the previous fight even if the attacker saw the victim again.
    var wound = repeated.Open("pmc", "target", 40f)!;
    FightLog.Shot(wound, 41f, 30f, true);
    FightLog.Hit(wound, 41.1f, 5, 9, 30f);
    var sighting = repeated.Open("pmc", "target", 65f)!;
    repeated.Death("target", "pmc", 66f, 5, 9, 30f);
    Check(wound.Result == "killed" && wound.Hits == 1 && wound.End == 66f, "late bleed keeps the original hit");
    Check(sighting.Hits == 0 && !sighting.Result.StartsWith("killed"), "no phantom shot on reacquisition");

    // Someone else's kill, and a death long after the fight.
    var c = log.Open("third", "x", 30f)!;
    log.Death("x", "fourth", 31f, 1, 1, 50f);
    Check(c.Result == "enemy died to someone else", "someone else's kill");
    var d = log.Open("third", "y", 40f)!;
    log.Death("third", "z", 400f, 1, 1, 50f);
    Check(d.Result == "lost" && d.End == 40f, "an old fight stays lost");

    // The log is bounded.
    var full = new FightLog();
    for (int i = 0; i < FightLog.MaxFights + 5; i++)
        full.Open("b" + i % 30, "e", i);
    Check(full.Fights.Count == FightLog.MaxFights && full.Dropped == 5, "bounded");

    // A frame allocates nothing and costs next to nothing.
    log.Frame();
    var clock = Stopwatch.StartNew();
    long before = GC.GetAllocatedBytesForCurrentThread();
    for (int i = 0; i < 1_000_000; i++)
        log.Frame();
    clock.Stop();
    Check(GC.GetAllocatedBytesForCurrentThread() == before, "a frame allocates");
    Check(clock.Elapsed.TotalMilliseconds / 1_000_000 < 0.001, "a frame takes over a microsecond");
    FightLog.Shot(b, 26f, 15f, true);
    FightLog.Hit(b, 26f, 2, 3, 20f);
    Check(GC.GetAllocatedBytesForCurrentThread() == before, "a shot allocates");

    // The zip: readable, and nothing in it that points at a person.
    var raid = new FightLog.Raid
    {
        Map = DebugZips.MapName("bigmap"),
        Host = "Fums-1",
        HostKind = "Fika headless",
        RaidClock = "13:20, day",
        EndedUtc = new DateTime(2026, 12, 30, 4, 18, 0),
        Preset = "Default",
        Tactics = "Hard",
        Seconds = 600f,
        Mods = ["SAIN 5.0.0", "JohnDoe's helper 1.0", "Fums-GOLDRIG 1"],
        Private = ["johndoe", "GoldRig", ""],
        Settings = () => throw new InvalidOperationException(@"C:\Users\johndoe"),
    };
    string name = DebugZips.FileName(raid.Map, raid.Host, raid.EndedUtc, log.Code);
    string path = DebugZips.Save(folder, name, log.Zip(raid));
    Check(Path.GetFileName(path) == "SAIN-debug-Customs-Fums_1-20261230-0418-" + log.Code + ".zip", "file name " + path);
    Check(DebugZips.MapOf(name) == "Customs" && DebugZips.HostOf(name) == "Fums_1", "map and host from the name");
    Check(DebugZips.FileName("../../x", "solo", raid.EndedUtc, log.Code).StartsWith("SAIN-debug-x-solo-"), "a strange map name");
    Check(DebugZips.ValidName(DebugZips.FileName("Woods", "Ёж", raid.EndedUtc, log.Code)) && DebugZips.ValidName(DebugZips.FileName("Woods", null, raid.EndedUtc, log.Code)), "a name in another alphabet, or none");
    foreach (var bad in new[] { "../" + name, name + "\n", name + ".exe", "SAIN-debug-..-solo-20261230-0418-ABCDEF.zip", "mine.zip", null })
        Check(!DebugZips.ValidName(bad), "takes the name " + bad);
    var all = new StringBuilder();
    using (var zip = ZipFile.OpenRead(path))
    {
        Check(string.Join(" ", zip.Entries.Select(e => e.FullName)) == "report.txt fights.csv settings.json", "files in the zip");
        foreach (var entry in zip.Entries)
            all.Append(new StreamReader(entry.Open()).ReadToEnd());
    }

    string text = all.ToString();
    foreach (var secret in new[] { "secret", "johndoe", "goldrig", folder, "Users" })
        Check(!text.Contains(secret, StringComparison.OrdinalIgnoreCase), "leaks " + secret);
    Check(text.Contains("Map: Customs") && text.Contains("ended 2026-12-30 04:18 UTC, 10:00 long, 13:20, day") && text.Contains("Raid host: Fums-1 (Fika headless)"), "map, time and host");
    Check(text.Contains("assault #1 at 42 m, fired 1.50 s after seeing them, 2 of 2 shots hit, 1 in the head, killed, headshot"), "report line");
    Check(text.Split('\n').First(l => l.StartsWith("00:10")).Split(',').Length == text.Split('\n').First(l => l.StartsWith("time,")).Split(',').Length + 1, "csv columns");

    // Only its own newest five stay.
    File.WriteAllText(Path.Combine(folder, "mine.zip"), "x");
    string Send(FightLog from, string map) => DebugZips.Save(folder, DebugZips.FileName(map, "solo", raid.EndedUtc, from.Code), from.Zip(raid));
    for (int i = 0; i < 8; i++)
        Send(new FightLog(), "m" + i);
    Check(DebugZips.List(folder).Length == DebugZips.KeepFiles && Directory.GetFiles(folder).Length == DebugZips.KeepFiles + 1, "keeps five");
    Check(File.Exists(Path.Combine(folder, "mine.zip")), "leaves other files alone");
    for (int i = 0; i < 4; i++)
        DebugZips.Save(folder, DebugZips.FileName("big", "solo", raid.EndedUtc, "ABCDE" + i), new byte[1_900_000]);
    Check(DebugZips.List(folder).Sum(f => f.Length) <= DebugZips.KeepBytes, "stays under 5 MB");

    var worst = new FightLog();
    for (int i = 0; i < FightLog.MaxFights; i++)
    {
        var f = worst.Open("b" + i % 60, "e" + i, i)!;
        (f.Role, f.Difficulty, f.Personality, f.Weapon, f.Health, f.Enemy) = ("bossKnight", "impossible", "GigaChad", "assaultRifle Caliber762x39", "BadlyInjured", "player");
        (f.Distance, f.Seen, f.FirstShot, f.Shots) = (i % 200, i, i + 1.234f, i % 90);
    }

    long size = worst.Zip(raid).Length;
    Check(size < 400_000, "a full log is " + size + " bytes");
    Console.WriteLine($"FightLog passed, a full log zips to {size / 1000} KB, a frame costs {clock.Elapsed.TotalMilliseconds:0} ns");
}
finally
{
    Directory.Delete(folder, true);
}
