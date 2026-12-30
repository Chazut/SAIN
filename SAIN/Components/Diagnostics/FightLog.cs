#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace SAIN.Components;

/// <summary>One bot against one enemy, from the first look or shot until one of them is dead or nothing happened for a while.</summary>
internal sealed class BotFight
{
    // Only to find the fight again when somebody dies. Never written.
    internal string BotId = "";
    internal string EnemyId = "";

    public int Bot;
    public string Role = "";
    public string Difficulty = "";
    public string Personality = "";
    public string Weapon = "";
    public string Health = "";
    public string Enemy = "";
    public float Start;
    public float Seen = -1f;
    public float InSight = -1f;
    public float Distance;
    public float Angle;
    public bool Heard;
    public float FirstShot = -1f;
    public float ShotDistance = -1f;
    public int Shots;
    public int Blind;
    public int Hits;
    public float LastHit = -1f;
    internal int LastFire = -1;
    internal float LastDamage = -1f;
    public readonly int[] Parts = new int[5];
    public float Last;
    public string Result = "";
    public float End = -1f;

    /// <summary>Seconds between seeing the enemy and the first shot, or -1 when it never fired or fired before it saw them.</summary>
    internal float ShotAfter
    {
        get { return Seen >= 0f && FirstShot >= Seen ? FirstShot - Seen : -1f; }
    }
}

/// <summary>
/// What a tester sends us when a bot feels wrong. SAIN tells it about a sighting, a shot, a hit and a death, it keeps them in memory and does
/// nothing else during the raid. The zip is made once the raid is over, on another thread. No names, ids or folders go in.
/// </summary>
internal sealed class FightLog
{
    internal const int MaxFights = 4000;
    internal const float QuietSeconds = 20f;
    private const int FrameSteps = 1000; // quarter milliseconds

    internal readonly List<BotFight> Fights = new();
    internal readonly string Code = Guid.NewGuid().ToString("N").Substring(0, 6).ToUpperInvariant();
    private readonly Dictionary<string, int> _numbers = new();
    private readonly int[] _frames = new int[FrameSteps + 1];
    private long _lastFrame;
    private long _worstFrame;
    private long _frameTicks;
    private long _frameCount;

    internal int Dropped { get; private set; }

    // ---- during the raid ----

    /// <summary>The fight this pair is in, or null when the last one is over.</summary>
    internal static BotFight? Current(BotFight? fight, float now)
    {
        return fight == null || fight.End >= 0f || now - fight.Last > QuietSeconds ? null : fight;
    }

    internal BotFight? Open(string bot, string enemy, float now)
    {
        if (Fights.Count >= MaxFights)
        {
            Dropped++;
            return null;
        }

        if (!_numbers.TryGetValue(bot, out int number))
        {
            _numbers[bot] = number = _numbers.Count + 1;
        }

        var fight = new BotFight
        {
            BotId = bot,
            EnemyId = enemy,
            Bot = number,
            Start = now,
            Last = now,
        };
        Fights.Add(fight);
        return fight;
    }

    internal static void Shot(BotFight fight, float now, float distance, bool visible)
    {
        if (fight.FirstShot < 0f)
        {
            fight.FirstShot = now;
            fight.ShotDistance = distance;
        }

        fight.Shots++;
        if (!visible)
        {
            fight.Blind++;
        }

        fight.Last = now;
    }

    /// <param name="part">The game's body part number: head, chest, stomach, two arms, two legs.</param>
    /// <param name="fire">The game's number of the shot. With the damage it tells one hit from the next.</param>
    internal static void Hit(BotFight fight, float now, int part, int fire, float damage)
    {
        fight.LastFire = fire;
        fight.LastDamage = damage;
        // Pellets of one shell, or one bullet through a leg into the other, land in the same frame: that's one shot that hit.
        if (fight.LastHit != now)
        {
            fight.Hits++;
            fight.LastHit = now;
        }
        fight.Last = now;
        int slot = part switch
        {
            0 => 0,
            1 => 1,
            2 => 2,
            3 or 4 => 3,
            5 or 6 => 4,
            _ => -1,
        };
        if (slot >= 0)
        {
            fight.Parts[slot]++;
        }
    }

    internal void Death(string victim, string? killer, float now, int part, int fire, float damage)
    {
        BotFight? fatal = null;
        bool hitRecorded = false;
        for (int i = Fights.Count - 1; i >= 0; i--)
        {
            var fight = Fights[i];
            if (fight.End >= 0f)
            {
                continue;
            }

            bool mine = fight.EnemyId == victim;
            if (!mine && fight.BotId != victim)
            {
                continue;
            }

            bool recent = now - fight.Last <= QuietSeconds;
            if (!mine)
            {
                fight.Result = !recent ? "lost" : fight.EnemyId == killer ? "bot was killed" : "bot died to someone else";
            }
            else if (fight.BotId == killer)
            {
                // Prefer the latest encounter, unless a bleed-out repeats a hit from an earlier one.
                bool sameHit = fight.Hits > 0 && fight.LastFire == fire && Math.Abs(fight.LastDamage - damage) <= 0.01f;
                if (fatal == null || (!hitRecorded && sameHit))
                {
                    fatal = fight;
                    hitRecorded = sameHit;
                }

                fight.Result = "lost";
                fight.End = fight.Last;
                continue;
            }
            else
            {
                fight.Result = recent ? "enemy died to someone else" : "lost";
            }

            fight.End = recent ? now : fight.Last;
        }

        if (fatal != null)
        {
            fatal.Result = part == 0 ? "killed, headshot" : "killed";
            fatal.End = now;
            // The death event can arrive before the hit event for the killing bullet.
            if (!hitRecorded)
            {
                Hit(fatal, now, part, fire, damage);
            }
        }
    }

    /// <summary>Once a frame: one clock reading and one count. Allocates nothing.</summary>
    internal void Frame()
    {
        long now = Stopwatch.GetTimestamp();
        if (_lastFrame != 0)
        {
            long ticks = now - _lastFrame;
            _frameTicks += ticks;
            _frameCount++;
            if (ticks > _worstFrame)
            {
                _worstFrame = ticks;
            }

            long step = ticks * 4000 / Stopwatch.Frequency;
            _frames[step < FrameSteps ? (int)step : FrameSteps]++;
        }

        _lastFrame = now;
    }

    // ---- after the raid ----

    internal sealed class Raid
    {
        public string Map = "";
        public string Preset = "";
        public string Tactics = "";
        public string Sain = "";
        public string Build = "";
        public string Spt = "";
        public string RaidClock = "";
        /// <summary>The SPT profile name of whoever ran the raid. The only name in the zip.</summary>
        public string Host = "";
        public string HostKind = "";
        public DateTime EndedUtc;
        public float Seconds;
        public int MostBots;
        public int Collections;
        public bool PresetChanged;
        public string[] Mods = Array.Empty<string>();
        /// <summary>Words that must not go out, should a mod have one in its name.</summary>
        public string[] Private = Array.Empty<string>();
        public Func<string>? Settings;
    }

    internal string FrameLine()
    {
        if (_frameCount == 0)
        {
            return "no frames counted";
        }

        double Ms(long ticks) => ticks * 1000d / Stopwatch.Frequency;
        double At(double share)
        {
            long want = (long)Math.Ceiling(_frameCount * share);
            long sum = 0;
            for (int i = 0; i < FrameSteps; i++)
            {
                sum += _frames[i];
                if (sum >= want)
                {
                    return (i + 1) / 4d;
                }
            }

            return Ms(_worstFrame);
        }

        long Over(int ms)
        {
            long sum = 0;
            for (int i = ms * 4; i <= FrameSteps; i++)
            {
                sum += _frames[i];
            }

            return sum;
        }

        double average = Ms(_frameTicks) / _frameCount;
        return Text(
            $"{1000d / average:0} fps average, {1000d / At(0.99):0} fps 1% low, {_frameCount} frames. Frame time: middle {At(0.5):0.0} ms, 95% under {At(0.95):0.0}, 99% under {At(0.99):0.0}, worst {Ms(_worstFrame):0}. Over 50 ms: {Over(50)}, over 100 ms: {Over(100)}"
        );
    }

    private static string Text(FormattableString text)
    {
        return text.ToString(CultureInfo.InvariantCulture);
    }

    private static string Number(float value, string format = "0.00")
    {
        return value < 0f || float.IsNaN(value) || float.IsInfinity(value) ? "" : value.ToString(format, CultureInfo.InvariantCulture);
    }

    internal static string Clock(float seconds)
    {
        int all = Math.Max(0, (int)seconds);
        return Text($"{all / 60:00}:{all % 60:00}");
    }

    internal string Csv()
    {
        var text = new StringBuilder(
            "time,bot,role,difficulty,personality,weapon,health,enemy,distance,angle,heardFirst,inSightBeforeSeen,seenToShot,shotDistance,shots,blind,hits,head,chest,stomach,arms,legs,length,result\n"
        );
        foreach (var f in Fights)
        {
            float end = f.End >= 0f ? f.End : f.Last;
            text.AppendJoin(
                ',',
                Clock(f.Start),
                f.Bot,
                f.Role,
                f.Difficulty,
                f.Personality,
                f.Weapon,
                f.Health,
                f.Enemy,
                Number(f.Distance, "0"),
                Number(f.Angle, "0"),
                f.Heard ? "yes" : "",
                Number(f.InSight),
                Number(f.ShotAfter),
                Number(f.ShotDistance, "0"),
                f.Shots,
                f.Blind,
                f.Hits,
                f.Parts[0],
                f.Parts[1],
                f.Parts[2],
                f.Parts[3],
                f.Parts[4],
                Number(end - f.Start, "0.0"),
                "\"" + (f.Result.Length == 0 ? "lost" : f.Result) + "\""
            );
            text.Append('\n');
        }

        return text.ToString();
    }

    internal string Report(Raid raid)
    {
        var text = new StringBuilder();
        void Line(string line = "") => text.Append(line).Append("\r\n");

        Line("SAIN debug report " + Code);
        Line();
        Line("SAIN " + raid.Sain + ", SPT " + raid.Spt + ", build " + raid.Build);
        Line("Preset: " + raid.Preset + (raid.PresetChanged ? " (changed during the raid)" : "") + ", combat tactics: " + raid.Tactics);
        Line("Map: " + raid.Map + ", at most " + raid.MostBots + " bots");
        Line(Text($"Time: ended {raid.EndedUtc:yyyy-MM-dd HH:mm} UTC, {Clock(raid.Seconds)} long, {raid.RaidClock} on the raid's clock"));
        Line("Raid host: " + raid.Host + " (" + raid.HostKind + ")");
        Line("Frame rate: " + FrameLine() + ". Memory clean-ups: " + raid.Collections);
        Line();
        var player = Fights.Where(f => f.Enemy == "player").ToList();
        Line("Fights with a player: " + player.Count);
        foreach (var f in player)
        {
            string shot =
                f.Shots == 0 ? "never fired"
                : f.ShotAfter >= 0f ? Text($"fired {f.ShotAfter:0.00} s after seeing them")
                : "fired before seeing them";
            Line(
                Text($"  {Clock(f.Start)}  {f.Role} #{f.Bot} at {f.Distance:0} m, {shot}, {f.Hits} of {f.Shots} shots hit")
                    + (f.Parts[0] > 0 ? ", " + f.Parts[0] + " in the head" : "")
                    + ", "
                    + (f.Result.Length == 0 ? "lost sight" : f.Result)
            );
        }

        Line();
        Line("All fights by bot type (fights, middle time from seeing to the first shot, shots hit, enemies killed)");
        foreach (var group in Fights.GroupBy(f => f.Role).OrderByDescending(g => g.Count()))
        {
            var waits = group.Select(f => f.ShotAfter).Where(v => v >= 0f).OrderBy(v => v).ToList();
            int shots = group.Sum(f => f.Shots);
            Line(
                Text($"  {group.Key}: {group.Count()}, ")
                    + (waits.Count == 0 ? "never fired" : Text($"{waits[waits.Count / 2]:0.00} s"))
                    + Text($", {group.Sum(f => f.Hits)} of {shots}, {group.Count(f => f.Result.StartsWith("killed", StringComparison.Ordinal))}")
            );
        }

        if (Dropped > 0)
        {
            Line("  " + Dropped + " more fights weren't recorded, the log was full");
        }

        Line();
        Line("Client mods:");
        foreach (var mod in raid.Mods)
        {
            Line("  " + Clean(mod, raid.Private));
        }

        return text.ToString();
    }

    internal static string Clean(string text, string[] words)
    {
        foreach (var word in words)
        {
            if (word is { Length: > 2 } && text.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "(left out)";
            }
        }

        return text;
    }

    /// <summary>Any thread.</summary>
    internal byte[] Zip(Raid raid)
    {
        using var bytes = new MemoryStream();
        using (var zip = new ZipArchive(bytes, ZipArchiveMode.Create, true))
        {
            Add(zip, "report.txt", Report(raid));
            Add(zip, "fights.csv", Csv());
            string settings;
            try
            {
                settings = raid.Settings?.Invoke() ?? "{}";
            }
            catch (Exception ex)
            {
                settings = "{\"error\":\"" + ex.GetType().Name + "\"}";
            }

            Add(zip, "settings.json", settings);
        }

        return bytes.ToArray();
    }

    private static void Add(ZipArchive zip, string name, string text)
    {
        var entry = zip.CreateEntry(name, CompressionLevel.Optimal);
        entry.LastWriteTime = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero); // the clock would give away a time zone
        using var stream = entry.Open();
        var bytes = new UTF8Encoding(false).GetBytes(text);
        stream.Write(bytes, 0, bytes.Length);
    }
}
