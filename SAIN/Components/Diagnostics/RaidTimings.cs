using System;
using System.Collections;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace SAIN.Components;

internal enum RaidPhase
{
    World,
    Players,
    Sound,
    Controller,
    Bots,
    Combat,
    Decisions,
    Vision,
    Look,
    Places,
    Directions,
    Raycasts,
}

// Exclusive elapsed time on the Unity thread. Timing a job includes scheduling
// and waiting for completion, never the gap between two coroutine resumptions.
internal sealed class RaidTimings : IDisposable
{
    [ThreadStatic] private static RaidTimings _active;
    private readonly long[] _ticks = new long[Enum.GetNames(typeof(RaidPhase)).Length];
    private readonly char[] _line = new char[512];
    private StreamWriter _writer;
    private int _frame = -1;
    private int _bots, _combat, _gc;
    private long _start, _windowTicks, _peak;
    private int _windowFrames, _peakFrame;
    private float _time, _flushAt;
    private int _depth;
    private RaidPhase _phase;

    private RaidTimings(string raid)
    {
        try
        {
            string dir = Path.Combine(BepInEx.Paths.BepInExRootPath, "SAIN", "Performance");
            Directory.CreateDirectory(dir);
            string file = Path.Combine(dir, raid + "-" + Guid.NewGuid().ToString("N") + ".frames.csv");
            _writer = new StreamWriter(new FileStream(file, FileMode.CreateNew, FileAccess.Write, FileShare.Read), new UTF8Encoding(false), 16384);
            _writer.WriteLine("frame,realtimeMs,frameUs,gc0,botTicks,combatTicks,totalUs," + string.Join("Us,", Enum.GetNames(typeof(RaidPhase))) + "Us");
            _writer.Flush();
            _active = this;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Fail(ex);
        }
    }

    internal static void Sync(ref RaidTimings owner, bool enabled, string raid)
    {
        if (enabled)
            owner ??= new RaidTimings(raid);
        else if (owner != null)
        {
            owner.Dispose();
            owner = null;
        }
    }

    internal static Scope Measure(RaidPhase phase) => _active == null ? default : new Scope(_active, phase);

    // Time only a synchronous MoveNext, including the final one that returns false.
    internal static IEnumerator Job(IEnumerator job, RaidPhase phase, bool persistent = false) =>
        !persistent && _active == null ? job : Track(job, phase);

    private static IEnumerator Track(IEnumerator job, RaidPhase phase)
    {
        try
        {
            while (true)
            {
                bool more;
                using (Measure(phase))
                    more = job.MoveNext();
                if (!more) yield break;
                yield return job.Current;
            }
        }
        finally
        {
            (job as IDisposable)?.Dispose();
        }
    }

    internal readonly struct Scope : IDisposable
    {
        private readonly RaidTimings _owner;
        private readonly RaidPhase _parent;

        internal Scope(RaidTimings owner, RaidPhase phase)
        {
            _owner = owner;
            _parent = owner._phase;
            if (owner._depth == 0)
            {
                int frame = Time.frameCount;
                if (frame != owner._frame) owner.Advance(frame);
            }
            if (phase == RaidPhase.Bots) owner._bots++;
            if (phase == RaidPhase.Combat) owner._combat++;
            long now = Stopwatch.GetTimestamp();
            if (owner._depth++ != 0) owner._ticks[(int)_parent] += now - owner._start;
            owner._phase = phase;
            owner._start = now;
        }

        public void Dispose()
        {
            if (_owner == null) return;
            long now = Stopwatch.GetTimestamp();
            _owner._ticks[(int)_owner._phase] += now - _owner._start;
            _owner._phase = _parent;
            _owner._depth--;
            _owner._start = now;
        }
    }

    private void Advance(int frame)
    {
        if (_frame >= 0)
        {
            // Unity reports the duration of the preceding frame. Never attach a
            // skipped frame's duration to a sample or invent one at shutdown.
            int duration = frame == _frame + 1 ? (int)(Time.unscaledDeltaTime * 1000000f) : -1;
            Write(duration);
            Array.Clear(_ticks, 0, _ticks.Length);
        }
        _frame = frame;
        _time = Time.realtimeSinceStartup;
        if (_flushAt == 0) _flushAt = _time + 30;
        _gc = GC.CollectionCount(0);
        _bots = _combat = 0;
    }

    private static long Us(long ticks) => (long)(ticks * (1000000d / Stopwatch.Frequency) + 0.5);

    private void Number(ref int index, long value)
    {
        if (index != 0) _line[index++] = ',';
        value.TryFormat(_line.AsSpan(index), out int n, default, CultureInfo.InvariantCulture);
        index += n;
    }

    private void Write(int duration)
    {
        if (_writer == null) return;
        try
        {
            long sum = 0;
            foreach (long t in _ticks) sum += t;
            int index = 0;
            Number(ref index, _frame);
            Number(ref index, (long)(_time * 1000d));
            Number(ref index, duration);
            Number(ref index, GC.CollectionCount(0) - _gc);
            Number(ref index, _bots);
            Number(ref index, _combat);
            Number(ref index, Us(sum));
            foreach (long t in _ticks) Number(ref index, Us(t));
            _writer.WriteLine(_line, 0, index);
            _windowTicks += sum;
            _windowFrames++;
            if (sum > _peak)
            {
                _peak = sum;
                _peakFrame = _frame;
            }
            if (_time >= _flushAt)
            {
                _writer.Flush();
                if (Logger.DebugEnabled)
                    Logger.LogDebug($"PERF F{_frame}: {_windowFrames} frames, tracked={Us(_windowTicks) / (1000d * _windowFrames):F3}ms/frame, max={Us(_peak) / 1000d:F3}ms@{_peakFrame}");
                _flushAt = _time + 30;
                _windowFrames = 0;
                _windowTicks = _peak = 0;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Fail(ex);
        }
    }

    private void Fail(Exception ex)
    {
        Close();
        Logger.LogWarning("SAIN frame timings stopped: " + ex.Message);
    }

    private void Close()
    {
        if (_active == this) _active = null;
        var writer = _writer;
        _writer = null;
        try { writer?.Dispose(); }
        catch (IOException ex) { Logger.LogWarning("SAIN frame timings: " + ex.Message); }
    }

    public void Dispose()
    {
        if (_frame >= 0) Write(-1);
        Close();
    }
}
