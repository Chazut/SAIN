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
//   - ManagedRaycast.ScheduleBatch runs each RaycastCommand with Physics.Raycast right away (a real game method on
//     this build, not an icall stub), filling the hit array like Unity's batch does (default hit = no collider).
//
// Results arrive in the same frame instead of the next one. Unity's native RaycastCommand.ScheduleBatch may work
// through the interop and would be faster; it is unproven (see the port plan, section 6.1), so it isn't used yet.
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

    public readonly int Length
    {
        get { return _array?.Length ?? 0; }
    }

    public T this[int index]
    {
        readonly get { return _array[index]; }
        set { _array[index] = value; }
    }

    public void Dispose()
    {
        _array = null;
    }

    public readonly T[] ToArray()
    {
        return _array == null ? [] : (T[])_array.Clone();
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
        return _array;
    }

    public readonly IEnumerator<T> GetEnumerator()
    {
        T[] array = _array ?? [];
        for (int i = 0; i < array.Length; i++)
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
    public readonly bool IsCompleted
    {
        get { return true; }
    }

    public readonly void Complete() { }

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
    /// Stand-in for RaycastCommand.ScheduleBatch: one Physics.Raycast per command, now, on the main thread.
    /// A miss leaves the default RaycastHit (collider == null), as Unity's batch does.
    /// Only call from the main thread.
    /// </summary>
    public static JobHandle ScheduleBatch(
        NativeArray<RaycastCommand> commands,
        NativeArray<RaycastHit> results,
        int minCommandsPerJob,
        JobHandle dependsOn = default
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
