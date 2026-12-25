#if SPT5
using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

// SPT 5.0 port: Unity Jobs replacement.
//
// On 5.0 the game is IL2CPP and SAIN runs on CoreCLR. A custom IJobFor struct from a plugin can't be scheduled
// (Unity's job system needs its Execute compiled into the IL2CPP build), and Unity.Collections.NativeArray<T> is an
// interop wrapper that can't hold SAIN's managed structs. So SAIN's job files use this small managed stand-in instead
// of Unity.Collections / Unity.Jobs. It keeps the same names and members SAIN used, so the job code reads the same:
//
//   - NativeArray<T> is a plain managed array (Allocator is ignored, Dispose just drops it).
//   - IJobFor.Schedule runs Execute(i) for every index right away, on the calling (main) thread.
//   - JobHandle is always completed; Complete() does nothing.
//   - ManagedRaycast.ScheduleBatch hands the commands to the game's own RaycastCommand.ScheduleBatch (worker threads,
//     as on 4.1; see NativeRaycastBatch.cs). Its JobHandle completes and copies the hits back on Complete() or when
//     IsCompleted is polled. If that path turns itself off, each RaycastCommand runs with Physics.Raycast right away
//     on the main thread instead (ScheduleManaged), filling the hit array like Unity's batch does.
namespace SAIN.ManagedJobs;

public enum Allocator
{
    Invalid = 0,
    None = 1,
    Temp = 2,
    TempJob = 3,
    Persistent = 4,
}

public enum NativeArrayOptions
{
    UninitializedMemory = 0,
    ClearMemory = 1,
}

[AttributeUsage(AttributeTargets.Field)]
public sealed class ReadOnlyAttribute : Attribute { }

[AttributeUsage(AttributeTargets.Field)]
public sealed class WriteOnlyAttribute : Attribute { }

[CollectionBuilder(typeof(NativeArrayBuilder), nameof(NativeArrayBuilder.Create))]
public struct NativeArray<T> : IDisposable, IEnumerable<T>
{
    private T[] _array;
    private int? _prefixLength;

    public NativeArray(int length, Allocator allocator, NativeArrayOptions options = NativeArrayOptions.ClearMemory)
    {
        if (length < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(length), "Length must be >= 0");
        }
        _array = new T[length];
    }

    public NativeArray(T[] array, Allocator allocator)
    {
        _array = (T[])array.Clone();
    }

    internal NativeArray(T[] array)
    {
        _array = array;
    }

    public readonly bool IsCreated
    {
        get { return _array != null; }
    }

    // The backing array itself (no copy), for NativeRaycastBatch.
    internal readonly T[] Backing => _array;

    public readonly int Length
    {
        get { return _prefixLength ?? _array?.Length ?? 0; }
    }

    // Keep the persistent backing arrays alive while scheduling only the current frame's commands.
    internal readonly NativeArray<T> Prefix(int count)
    {
        if ((uint)count > (uint)Length) throw new ArgumentOutOfRangeException(nameof(count));
        return new NativeArray<T>(_array) { _prefixLength = count };
    }

    public T this[int index]
    {
        readonly get { return _array[index]; }
        set { _array[index] = value; }
    }

    public void Dispose()
    {
        _array = null;
        _prefixLength = null;
    }

    public readonly T[] ToArray()
    {
        return AsSpan().ToArray();
    }

    public readonly void CopyFrom(T[] array)
    {
        Array.Copy(array, _array, Length);
    }

    public readonly void CopyTo(T[] array)
    {
        Array.Copy(_array, array, Length);
    }

    public readonly Span<T> AsSpan()
    {
        return _array.AsSpan(0, Length);
    }

    public readonly IEnumerator<T> GetEnumerator()
    {
        T[] array = _array ?? [];
        for (int i = 0; i < Length; i++)
        {
            yield return array[i];
        }
    }

    readonly IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}

public static class NativeArrayBuilder
{
    public static NativeArray<T> Create<T>(ReadOnlySpan<T> items)
    {
        return new NativeArray<T>(items.ToArray());
    }
}

public struct JobHandle
{
    // Set only for a raycast batch running on Unity's job system (ManagedRaycast.ScheduleBatch); null = done.
    internal NativeRaycastBatch Batch;

    public readonly bool IsCompleted
    {
        get { return Batch == null || Batch.Poll(); }
    }

    public readonly void Complete()
    {
        Batch?.Finish();
    }

    public static JobHandle CombineDependencies(JobHandle a, JobHandle b)
    {
        return default;
    }
}

public interface IJobFor
{
    void Execute(int index);
}

public static class JobForExtensions
{
    /// <summary>Runs the job for every index now, on this thread.</summary>
    public static JobHandle Schedule<T>(this T job, int arrayLength, JobHandle dependency)
        where T : struct, IJobFor
    {
        for (int i = 0; i < arrayLength; i++)
        {
            job.Execute(i);
        }
        return default;
    }

    public static JobHandle ScheduleParallel<T>(this T job, int arrayLength, int innerloopBatchCount, JobHandle dependency)
        where T : struct, IJobFor
    {
        return Schedule(job, arrayLength, dependency);
    }

    public static void Run<T>(this T job, int arrayLength)
        where T : struct, IJobFor
    {
        Schedule(job, arrayLength, default);
    }
}

public static class ManagedRaycast
{
    /// <summary>
    /// RaycastCommand.ScheduleBatch on Unity's job system (NativeRaycastBatch), or, if that is off, one Physics.Raycast
    /// per command now. Either way a miss leaves the default RaycastHit (collider == null). Only call from the main thread.
    /// </summary>
    public static JobHandle ScheduleBatch(
        NativeArray<RaycastCommand> commands,
        NativeArray<RaycastHit> results,
        int minCommandsPerJob,
        JobHandle dependsOn = default
    )
    {
        if (NativeRaycastBatch.Usable && commands.Length > 0)
        {
            var batch = NativeRaycastBatch.TrySchedule(commands, results, minCommandsPerJob);
            if (batch != null)
            {
                return new JobHandle { Batch = batch };
            }
        }
        return ScheduleManaged(commands, results, minCommandsPerJob);
    }

    /// <summary>The 5.0 port's first stand-in: one Physics.Raycast per command, now, on the main thread.</summary>
    internal static JobHandle ScheduleManaged(
        NativeArray<RaycastCommand> commands,
        NativeArray<RaycastHit> results,
        int minCommandsPerJob
    )
    {
        int count = Math.Min(commands.Length, results.Length);
        for (int i = 0; i < count; i++)
        {
            RaycastCommand command = commands[i];
            QueryParameters query = command.queryParameters;
            if (Physics.Raycast(command.from, command.direction, out RaycastHit hit, command.distance, query.layerMask, query.hitTriggers))
            {
                results[i] = hit;
            }
            else
            {
                results[i] = default;
            }
        }
        return default;
    }
}
#endif
