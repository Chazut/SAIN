using System.Collections;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using BepInEx;
using SAIN;
using SAIN.Components;
using UnityEngine;

int passed = 0;
void Check(bool ok, string description)
{
    if (!ok) throw new InvalidOperationException(description);
    passed++;
}

var scratch = Directory.CreateTempSubdirectory("SAIN-timings-");
Paths.Root = scratch.FullName;
RaidTimings owner = null;
string raid = "quiet";
void Sync() => RaidTimings.Sync(ref owner, Logger.DebugEnabled, raid);
void Frame(int frame, float time, float delta = .015625f)
{
    Time.Frame = frame;
    Time.Now = time;
    Time.Delta = delta;
}
string[] Logs(string id) => Directory.GetFiles(scratch.FullName, id + "-*.frames.csv", SearchOption.AllDirectories);
Dictionary<string,long>[] Read(string id)
{
    using var stream = new FileStream(Logs(id).Single(), FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
    using var reader = new StreamReader(stream);
    string[] lines = reader.ReadToEnd().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
    string[] keys = lines[0].Split(',');
    Check(keys.Skip(7).SequenceEqual(Enum.GetNames<RaidPhase>().Select(p => p + "Us")), "one column per phase");
    var rows = new List<Dictionary<string,long>>();
    foreach (string line in lines.Skip(1))
    {
        long[] values = line.Split(',').Select(s => long.Parse(s, CultureInfo.InvariantCulture)).ToArray();
        Check(values.Length == keys.Length, "complete frame row");
        long phases = values.Skip(7).Sum();
        int nonzero = values.Skip(7).Count(v => v > 0);
        Check(Math.Abs(phases - values[6]) <= (nonzero + 1) / 2, "exclusive phase sum within microsecond rounding");
        rows.Add(keys.Zip(values).ToDictionary(k => k.First, k => k.Second));
    }
    return rows.ToArray();
}

// Warm up generics and JIT before measuring only the disabled hot path.
IEnumerator reusable = Array.Empty<int>().GetEnumerator();
void DisabledLoop()
{
    for (int i = 0; i < 50_000; i++)
    {
        Sync();
        using var outer = RaidTimings.Measure(RaidPhase.World);
        using var inner = RaidTimings.Measure(RaidPhase.Combat);
        if (!ReferenceEquals(reusable, RaidTimings.Job(reusable, RaidPhase.Raycasts)))
            throw new InvalidOperationException("disabled job wrapper");
    }
}
void CheckDisabled()
{
    int paths = Paths.Reads, time = Time.Reads, reports = Logger.Reports.Count;
    DisabledLoop();
    long before = GC.GetAllocatedBytesForCurrentThread();
    DisabledLoop();
    long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
    Check(bytes == 0, $"disabled timing allocated {bytes} bytes");
    Check(owner == null && Paths.Reads == paths && Time.Reads == time && Logger.Reports.Count == reports,
        "disabled scopes do not touch files, Unity clocks or log formatting");
}

static void Work()
{
    long start = Stopwatch.GetTimestamp();
    while (Stopwatch.GetElapsedTime(start).TotalMilliseconds < 1) { }
}

bool disposed = false;
IEnumerator TwoSteps()
{
    try { Work(); yield return "next"; Work(); }
    finally { disposed = true; }
}

try
{
    CheckDisabled();
    Logger.Debug = true;
    Logger.Quiet = true;
    CheckDisabled();
    Check(!scratch.EnumerateFileSystemInfos().Any(), "quiet mode creates no files or directories");
    var original = TwoSteps();
    var pending = RaidTimings.Job(original, RaidPhase.Vision, persistent: true);
    Check(!ReferenceEquals(original, pending), "a persistent coroutine can outlive quiet mode");

    raid = "nested";
    Logger.Quiet = false;
    Sync();
    Sync();
    Frame(10, 4);
    long start = Stopwatch.GetTimestamp();
    using (RaidTimings.Measure(RaidPhase.World))
    {
        Work();
        using (RaidTimings.Measure(RaidPhase.Bots))
        {
            Work();
            using (RaidTimings.Measure(RaidPhase.Combat)) Work();
            using (RaidTimings.Measure(RaidPhase.Bots)) Work();
        }
        Work();
    }
    GC.Collect(0, GCCollectionMode.Forced, blocking: true);
    using (RaidTimings.Measure(RaidPhase.Sound)) Work();
    double wallUs = Stopwatch.GetElapsedTime(start).TotalMicroseconds;
    Frame(11, 5);
    using (RaidTimings.Measure(RaidPhase.Players)) Work();
    Frame(14, 6);
    using (RaidTimings.Measure(RaidPhase.Look)) Work();
    Logger.Quiet = true;
    Sync();
    var rows = Read(raid);
    Check(rows.Select(r => r["frame"]).SequenceEqual(new long[] {10,11,14}), "multiple scopes share frame rows");
    var first = rows[0];
    Check(first["frameUs"] == 15625 && first["realtimeMs"] == 4000, "next delta belongs to previous frame");
    Check(first["gc0"] > 0 && first["botTicks"] == 2 && first["combatTicks"] == 1, "GC and counters span the entire frame");
    Check(first["WorldUs"] >= 1999 && first["BotsUs"] >= 1999 && first["CombatUs"] >= 999
        && first["SoundUs"] >= 999 && first["totalUs"] <= wallUs + 1, "nested scopes resume their parent without double charging");
    Check(rows[1]["PlayersUs"] >= 999 && rows[1]["botTicks"] == 0 && rows[1]["BotsUs"] == 0, "new frame clears counters");
    Check(rows[1]["frameUs"] == -1 && rows[2]["frameUs"] == -1, "gaps and final frame have unknown duration");
    CheckDisabled();

    raid = "jobs";
    Logger.Quiet = false;
    Sync();
    Frame(21, 12);
    start = Stopwatch.GetTimestamp();
    Check(pending.MoveNext() && (string)pending.Current == "next", "persistent job resumes after enabling debug");
    wallUs = Stopwatch.GetElapsedTime(start).TotalMicroseconds;
    Thread.Sleep(35);
    start = Stopwatch.GetTimestamp();
    Check(!pending.MoveNext() && disposed, "job completes and disposes its source");
    wallUs += Stopwatch.GetElapsedTime(start).TotalMicroseconds;
    Frame(22, 13);
    disposed = false;
    var abandoned = RaidTimings.Job(TwoSteps(), RaidPhase.Directions);
    Check(abandoned.MoveNext(), "active job has one suspension");
    ((IDisposable)abandoned).Dispose();
    Check(disposed, "early disposal reaches the source");
    Logger.Debug = false;
    Sync();
    rows = Read(raid);
    Check(rows[0]["VisionUs"] >= 1999 && rows[0]["VisionUs"] <= wallUs + 1, "time both MoveNext calls and exclude the suspended interval");
    Check(rows[1]["DirectionsUs"] >= 999, "non-persistent job tracked while active");

    raid = "summary";
    Logger.Debug = true;
    Sync();
    Frame(30, 50);
    using (RaidTimings.Measure(RaidPhase.World)) Work();
    Frame(31, 79);
    using (RaidTimings.Measure(RaidPhase.World)) Work();
    Frame(32, 80);
    using (RaidTimings.Measure(RaidPhase.World)) Work();
    Check(Logger.Reports.Count == 0, "no early summary for an incomplete frame");
    Frame(33, 81);
    using (RaidTimings.Measure(RaidPhase.World)) Work();
    Check(Logger.Reports.Single().Contains("F32: 3 frames, tracked=") && Logger.Reports[0].Contains("ms/frame, max="),
        "30 second summary includes frame count, average and peak");
    Check(Read(raid).Length == 3, "summary flushes completed frames before shutdown");
    Logger.Quiet = true;
    Sync();
    Check(Read(raid).Length == 4 && Logger.Reports.Count == 1, "quiet transition closes the last frame without reporting again");

    // A regular file in place of the root forces a portable directory creation failure.
    Paths.Root = Path.Combine(scratch.FullName, "blocked");
    File.WriteAllText(Paths.Root, "x");
    Logger.Quiet = false;
    int reads = Paths.Reads;
    for (int i = 0; i < 10; i++) Sync();
    Check(Logger.Warnings.Count == 1 && Paths.Reads == reads + 1, "failed initialisation logs only once without retry");
    Check(ReferenceEquals(reusable, RaidTimings.Job(reusable, RaidPhase.Bots)), "failed owner is inactive");
    Logger.Debug = false;
    Sync();
    Paths.Root = scratch.FullName;
    raid = "partial";
    Logger.Debug = true;
    Sync();
    var writer = typeof(RaidTimings).GetField("_writer", BindingFlags.NonPublic | BindingFlags.Instance);
    ((StreamWriter)writer.GetValue(owner)).Dispose();
    var broken = new BrokenWriter();
    writer.SetValue(owner, broken);
    Frame(40, 100);
    using (RaidTimings.Measure(RaidPhase.Players)) Work();
    Frame(41, 101);
    using (RaidTimings.Measure(RaidPhase.Bots)) Work();
    Check(broken.Closed && Logger.Warnings.Count == 2, "write failure closes the writer and reports once");
    reads = Paths.Reads;
    var clock = Time.Reads;
    DisabledLoop();
    Check(Time.Reads == clock && Paths.Reads == reads && Logger.Warnings.Count == 2, "failed write releases timing and does not retry each frame");
    Logger.Debug = false;
    Sync();
    raid = "recovered";
    Logger.Debug = true;
    Sync();
    Frame(45, 115);
    using (RaidTimings.Measure(RaidPhase.World)) Work();
    Logger.Debug = false;
    Sync();
    Check(Read(raid).Length == 1, "explicit debug reactivation can recover after I/O failure");
    Console.WriteLine($"PASS {passed} raid timing checks. Disabled loop allocated 0 bytes.");
}
finally
{
    owner?.Dispose();
    scratch.Delete(recursive: true);
}

internal sealed class BrokenWriter() : StreamWriter(Stream.Null)
{
    public bool Closed;
    public override void WriteLine(char[] buffer, int index, int count) => throw new IOException("test failure");
    protected override void Dispose(bool disposing) { Closed = true; base.Dispose(disposing); }
}
