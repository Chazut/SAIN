using System.Collections;
using System.Collections.Generic;
using SAIN.Components.PlayerComponentSpace;
using UnityEngine;
#if SPT5
using SAIN.ManagedJobs;
using SAIN.Models.PlayerData;
#else
using SAIN.Burst;
using Unity.Collections;
using Unity.Jobs;
#endif

namespace SAIN.Components.BotControllerSpace.Classes.Raycasts;

public class DirectionDataJob : BotManagerBase
{
    private readonly List<PlayerComponent> _players = [];
    private NativeArray<Vector3> _positions;
    private NativeArray<PlayerPairDirection> _results;
#if !SPT5
    private JobHandle _handle;
#endif

    public DirectionDataJob(BotManagerComponent botController)
        : base(botController)
    {
        botController.StartCoroutine(RaidTimings.Job(DirectionDataJobLoop(), RaidPhase.Directions, persistent: true));
    }

    private IEnumerator DirectionDataJobLoop()
    {
        yield return null;
        while (GameWorldComponent.Instance != null)
        {
            var players = GameWorldComponent.Instance.PlayerTracker?.AlivePlayerArray;
            if (players == null || players.Count <= 1)
            {
                yield return null;
                continue;
            }

            int count = GatherPositions(players);
            if (count > 0)
            {
#if SPT5
                // IL2CPP cannot schedule a plugin-defined IJob. Compute each unordered pair once.
                for (int i = 0; i < count; i++)
                {
                    _results[i * count + i] = default;
                    for (int j = i + 1; j < count; j++)
                    {
                        Vector3 direction = _positions[j] - _positions[i];
                        float distance = direction.magnitude;
                        Vector3 normal = distance > 1e-5f ? direction / distance : Vector3.zero;
                        _results[i * count + j] = new(direction, normal, distance);
                        _results[j * count + i] = new(-direction, -normal, distance);
                    }
                }
#else
                _handle = new PlayerDirectionMatrixJob
                {
                    Positions = _positions,
                    Count = count,
                    Results = _results,
                }.Schedule(count, 1);
                JobHandle.ScheduleBatchedJobs();

                // schedule job and wait for next frame to read data
#endif
                yield return null;
#if SPT5
                if (!_results.IsCreated) yield break;
#else

                _handle.Complete();
#endif
                ApplyResults(count);
            }

            yield return null;
        }
    }

    private int GatherPositions(HashSet<PlayerComponent> players)
    {
        _players.Clear();
        foreach (PlayerComponent player in players)
        {
            if (player != null && player.OtherPlayersData != null)
            {
                player.DirectionMatrixIndex = _players.Count;
                _players.Add(player);
            }
        }

        int count = _players.Count;
        EnsureCapacity(count);
        for (int i = 0; i < count; i++)
        {
            _positions[i] = _players[i].Position;
        }

        return count;
    }

    private void ApplyResults(int count)
    {
        for (int i = 0; i < count; i++)
        {
            PlayerComponent owner = _players[i];
            List<OtherPlayerData> others = owner?.OtherPlayersData?.DataList;
            if (others == null)
            {
                continue;
            }

            int row = i * count;
            Vector3 ownerPosition = _positions[i];
            for (int j = 0; j < others.Count; j++)
            {
                PlayerComponent other = others[j].OtherPlayerComponent;
                if (other == null)
                {
                    continue;
                }

                // Players outside this pass, such as ones not yet in the alive list, fall back to a direct calculation.
                int index = other.DirectionMatrixIndex;
                if (index >= 0 && index < count && _players[index] == other)
                {
                    others[j].DistanceData.Set(_positions[index], _results[row + index]);
                }
                else
                {
                    others[j].DistanceData.Set(ownerPosition, other.Position);
                }
            }
        }

        _players.Clear();
    }

    private void EnsureCapacity(int count)
    {
        if (_positions.IsCreated && _positions.Length >= count)
        {
            return;
        }

        DisposeArrays();
        int capacity = Mathf.NextPowerOfTwo(Mathf.Max(count, 32));
        _positions = new NativeArray<Vector3>(capacity, Allocator.Persistent);
        _results = new NativeArray<PlayerPairDirection>(capacity * capacity, Allocator.Persistent);
    }

    private void DisposeArrays()
    {
        if (_positions.IsCreated)
        {
            _positions.Dispose();
        }

        if (_results.IsCreated)
        {
            _results.Dispose();
        }
    }

    public void Dispose()
    {
#if !SPT5
        _handle.Complete();
#endif
        DisposeArrays();
    }
}
