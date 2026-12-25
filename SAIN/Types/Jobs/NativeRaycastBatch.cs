#if SPT5
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Il2CppInterop.Runtime;
using UnityEngine;
using UnityAllocator = Unity.Collections.Allocator;
using UnityJobHandle = Unity.Jobs.JobHandle;
using UnityRaycastCommands = Unity.Collections.NativeArray<UnityEngine.RaycastCommand>;
using UnityRaycastHits = Unity.Collections.NativeArray<UnityEngine.RaycastHit>;

namespace SAIN.ManagedJobs;

/// <summary>
/// SPT 5.0 port: SAIN's raycast batches on Unity's job system, as on 4.1. The commands are copied into unmanaged
/// memory, wrapped in IL2CPP NativeArrays (the interop's field constructor, no IL2CPP allocation) and handed to the
/// game's own RaycastCommand.ScheduleBatch, so the raycasts run on worker threads. Finish() completes the job and
/// copies the hits back into SAIN's managed array.
///
/// The managed stand-in (ManagedRaycast.ScheduleManaged: one Physics.Raycast interop call per command on the main
/// thread) cost about 2.4 ms a frame with 40 bots on Interchange. It stays as the fallback: this path turns itself off
/// for the session if the struct sizes differ, if its first batch disagrees with Physics.Raycast, or on any exception.
/// </summary>
internal sealed unsafe class NativeRaycastBatch
{
    private static bool _checked;
    private static bool _usable = true;
    private static bool _verified;
    private static readonly List<NativeRaycastBatch> _pending = new();

    internal static bool Usable
    {
        get
        {
            if (!_checked)
            {
                _checked = true;
                _usable = SizesMatch();
            }
            return _usable;
        }
    }

    private RaycastHit[] _results;
    private RaycastCommand[] _commands;
    private UnityJobHandle _handle;
    private void* _commandBuffer;
    private void* _hitBuffer;
    private int _count;
    private int _frame;
    private bool _done;

    internal static NativeRaycastBatch TrySchedule(NativeArray<RaycastCommand> commands, NativeArray<RaycastHit> results, int minCommandsPerJob)
    {
        try
        {
            SweepAbandoned();
            int count = Math.Min(commands.Length, results.Length);
            var batch = new NativeRaycastBatch
            {
                _count = count,
                _results = ArrayOf(results),
                _commands = ArrayOf(commands),
                _frame = Time.frameCount,
            };
            nuint commandBytes = (nuint)(count * Unsafe.SizeOf<RaycastCommand>());
            nuint hitBytes = (nuint)(count * Unsafe.SizeOf<RaycastHit>());
            batch._commandBuffer = NativeMemory.AlignedAlloc(commandBytes, 16);
            batch._hitBuffer = NativeMemory.AlignedAlloc(hitBytes, 16);
            NativeMemory.Clear(batch._hitBuffer, hitBytes);
            fixed (RaycastCommand* source = commands.AsSpan())
            {
                Buffer.MemoryCopy(source, batch._commandBuffer, (long)commandBytes, (long)commandBytes);
            }
            var nativeCommands = new UnityRaycastCommands(batch._commandBuffer, count, UnityAllocator.None);
            var nativeHits = new UnityRaycastHits(batch._hitBuffer, count, UnityAllocator.None);
            batch._handle = RaycastCommand.ScheduleBatch(nativeCommands, nativeHits, Math.Max(1, minCommandsPerJob), default(UnityJobHandle));
            _pending.Add(batch);
            return batch;
        }
        catch (Exception ex)
        {
            Disable($"scheduling failed: {ex.Message}");
            return null;
        }
    }

    /// <summary>True once the hits are in SAIN's array. Copies them over if the job has finished.</summary>
    internal bool Poll()
    {
        if (_done)
        {
            return true;
        }
        try
        {
            if (!_handle.IsCompleted)
            {
                return false;
            }
        }
        catch
        {
            // fall through: Finish() completes it
        }
        Finish();
        return true;
    }

    internal void Finish()
    {
        if (_done)
        {
            return;
        }
        _done = true;
        _pending.Remove(this);
        try
        {
            _handle.Complete();
            new ReadOnlySpan<RaycastHit>(_hitBuffer, _count).CopyTo(_results);
            if (!_verified)
            {
                Verify();
            }
        }
        catch (Exception ex)
        {
            Disable($"completing failed: {ex.Message}");
            // the job's own results are unusable; redo this batch the old way so the caller still gets hits
            if (_commands != null) ManagedRaycast.ScheduleManaged(new NativeArray<RaycastCommand>(_commands), new NativeArray<RaycastHit>(_results), 1);
        }
        finally
        {
            NativeMemory.AlignedFree(_commandBuffer);
            NativeMemory.AlignedFree(_hitBuffer);
            _commandBuffer = null;
            _hitBuffer = null;
            _commands = null;
        }
    }

    // First finished batch of the session: every hit must match Physics.Raycast (the old path), else turn off.
    private void Verify()
    {
        _verified = true;
        int compared = 0;
        int mismatched = 0;
        for (int i = 0; i < _count && compared < 64; i++)
        {
            RaycastCommand command = _commands[i];
            float length = command.direction.magnitude;
            if (length < 0.999f || length > 1.001f)
            {
                continue; // both paths normalise differently for a non-unit direction; compare only unit rays
            }
            compared++;
            QueryParameters query = command.queryParameters;
            bool hit = Physics.Raycast(command.from, command.direction, out RaycastHit expected, command.distance, query.layerMask, query.hitTriggers);
            RaycastHit got = _results[i];
            bool gotHit = got.colliderInstanceID != 0;
            if (hit != gotHit || hit && (expected.colliderInstanceID != got.colliderInstanceID || (expected.point - got.point).sqrMagnitude > 1e-4f))
            {
                mismatched++;
            }
        }
        if (mismatched > 0)
        {
            Disable($"first batch disagreed with Physics.Raycast on {mismatched} of {compared} rays");
            ManagedRaycast.ScheduleManaged(new NativeArray<RaycastCommand>(_commands), new NativeArray<RaycastHit>(_results), 1);
            return;
        }
        Logger.LogAlways($"[SAIN] raycast batches run on Unity's job system (checked {compared} rays against Physics.Raycast: all match)");
    }

    // A batch nobody completed (its owner was disposed mid-flight) is finished after a second, so its memory is freed.
    private static void SweepAbandoned()
    {
        if (_pending.Count == 0)
        {
            return;
        }
        int frame = Time.frameCount;
        for (int i = _pending.Count - 1; i >= 0; i--)
        {
            if (i < _pending.Count && frame - _pending[i]._frame > 120)
            {
                _pending[i].Finish();
            }
        }
    }

    private static void Disable(string reason)
    {
        if (!_usable)
        {
            return;
        }
        _usable = false;
        Logger.LogWarning($"[SAIN] raycast batches back on the main thread for this session: {reason}");
    }

    private static bool SizesMatch()
    {
        try
        {
            uint align = 0;
            int command = (int)IL2CPP.il2cpp_class_value_size(Il2CppClassPointerStore<RaycastCommand>.NativeClassPtr, ref align);
            int hit = (int)IL2CPP.il2cpp_class_value_size(Il2CppClassPointerStore<RaycastHit>.NativeClassPtr, ref align);
            if (command == Unsafe.SizeOf<RaycastCommand>() && hit == Unsafe.SizeOf<RaycastHit>())
            {
                return true;
            }
            Logger.LogWarning($"[SAIN] raycast batches stay on the main thread: struct sizes differ (command {command} vs {Unsafe.SizeOf<RaycastCommand>()}, hit {hit} vs {Unsafe.SizeOf<RaycastHit>()})");
        }
        catch (Exception ex)
        {
            Logger.LogWarning($"[SAIN] raycast batches stay on the main thread: size check failed: {ex.Message}");
        }
        return false;
    }

    private static T[] ArrayOf<T>(NativeArray<T> array) => array.Backing;
}
#endif
