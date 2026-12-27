using System;
using System.Collections;
using System.Collections.Generic;
using SAIN.Helpers;
using SAIN.Models.Enums;
using SAIN.Models.Structs;
using SAIN.SAINComponent.Classes.EnemyClasses;
using UnityEngine;
#if SPT5
using SAIN.ManagedJobs;
#else
using Unity.Collections;
using Unity.Jobs;
#endif

namespace SAIN.Components;

public class VisionRaycastJob : BotManagerBase
{
    private static readonly QueryParameters _losParams = new(LayersMaskController.HighPolyWithTerrainNoGrassMask);
    private static readonly QueryParameters _visParams = new(LayersMaskController.AI);
    private static readonly QueryParameters _shootParams = new(LayersMaskController.HighPolyWithTerrainMaskAI);

    private const float VISION_UPDATE_INTERVAL = 1f / 30f;
    private const int RAYCAST_CHECKS = 3;

    private bool _disposed = false;
    private readonly List<Enemy> _enemies = [];
    private readonly HashSet<string> _faultsReported = [];
    private SAINBodyPartRaycast[] _samples = [];
    private readonly EnemyPartDataClass.BatchColliders _resolved = new();

    // Physics poses cannot advance during this synchronous command-building pass.
#if SPT5
    // Each target shares one list of collider wrappers across all observers.
    // Avoid the native GetHashCode call for every body part of every pair.
    private readonly Dictionary<BodyPartCollider, EnemyPartDataClass.ColliderSample> _colliderSamples = new(ReferenceEqualityComparer.Instance);
#else
    private readonly Dictionary<BodyPartCollider, EnemyPartDataClass.ColliderSample> _colliderSamples = new();
#endif

    public VisionRaycastJob(BotManagerComponent botcontroller)
        : base(botcontroller)
    {
        botcontroller.StartCoroutine(RaidTimings.Job(EnemyVisionJob(), RaidPhase.Vision, persistent: true));
        botcontroller.StartCoroutine(RaidTimings.Job(UpdateEFTVision(), RaidPhase.Look, persistent: true));
    }

    private IEnumerator EnemyVisionJob()
    {
        var clock = new VisionSweepClock(Time.timeAsDouble);
        while (BotController != null && !_disposed)
        {
            if (!clock.TryStart(Time.timeAsDouble, out double sweepTime))
            {
                yield return null;
                continue;
            }

            // An exception that leaves the coroutine ends vision for every bot until the raid is over
            bool scheduled = false;
            try
            {
                scheduled = ScheduleBatch((float)sweepTime);
            }
            catch (Exception ex)
            {
                ReportFault("schedule", ex);
                CompleteBatch();
            }

            if (scheduled)
            {
                yield return null;
                if (_disposed)
                {
                    yield break;
                }

                try
                {
                    ReadBatch();
                }
                catch (Exception ex)
                {
                    ReportFault("read", ex);
                }
            }
        }
    }

    private bool ScheduleBatch(float sweepTime)
    {
        HashSet<BotComponent> bots = BotController.BotSpawnController?.SAINBots;
        if (bots == null || bots.Count == 0)
        {
            return false;
        }

        int totalParts = FindEnemies(bots, _enemies, sweepTime);
        if (totalParts == 0)
        {
            return false;
        }

        ReserveBatch(totalParts);
        // Only submit the live prefix. A single-hit command writes a zero collider ID on a miss.
        _raycastCount = totalParts * RAYCAST_CHECKS;
#if SPT5
        var commands = _commands.Prefix(_raycastCount);
#else
        var commands = _commands.GetSubArray(0, _raycastCount);
#endif
        CreateCommands(commands, _enemies.Count);
#if SPT5
        _handle = ManagedRaycast.ScheduleBatch(commands, _hits.Prefix(_raycastCount), 32);
#else
        _handle = RaycastCommand.ScheduleBatch(commands, _hits.GetSubArray(0, _raycastCount), 32);
#endif
        _batchPending = true;
        return true;
    }

    private void ReadBatch()
    {
        CompleteBatch();
#if SPT5
        AnalyzeHits(_hits.Prefix(_raycastCount), _commands.Prefix(_raycastCount), _enemies.Count);
#else
        AnalyzeHits(_hits.GetSubArray(0, _raycastCount), _commands.GetSubArray(0, _raycastCount), _enemies.Count);
#endif
    }

    private void ReportFault(string stage, Exception ex)
    {
        if (_faultsReported.Add(stage + ex.GetType().FullName))
        {
            Logger.LogError($"[SAIN] Vision job threw in its {stage} step: {ex}");
        }
    }

    private IEnumerator UpdateEFTVision()
    {
        WaitForSeconds wait = new(VISION_UPDATE_INTERVAL);
        WaitForFixedUpdate waitForFixedUpdate = new();
        yield return wait;
        while (BotController != null)
        {
            yield return waitForFixedUpdate;
            HashSet<BotComponent> botGroup1 = BotController.BotSpawnController.BotGroup1;
            if (botGroup1.Count > 0)
            {
                float currentTime = Time.time;
                foreach (var bot in botGroup1)
                {
                    bot.Vision.BotLook.UpdateLook(currentTime);
                }
            }

            yield return null;

            yield return waitForFixedUpdate;
            HashSet<BotComponent> botGroup2 = BotController.BotSpawnController.BotGroup2;
            if (botGroup2.Count > 0)
            {
                float currentTime = Time.time;
                foreach (var bot in botGroup2)
                {
                    bot.Vision.BotLook.UpdateLook(currentTime);
                }
            }

            yield return null;
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        ReleaseBatch();
        _enemies.Clear();
        _samples = [];
        _colliderSamples.Clear();
    }

    private JobHandle _handle;
    private bool _batchPending;
    private int _raycastCount;
    private NativeArray<RaycastHit> _hits;
    private NativeArray<RaycastCommand> _commands;

    private void ReserveBatch(int parts)
    {
        if (_samples.Length >= parts && _commands.IsCreated && _hits.IsCreated)
        {
            return;
        }

        ReleaseBatch();
        int capacity = Mathf.NextPowerOfTwo(parts);
        _samples = new SAINBodyPartRaycast[capacity];
        _commands = new(capacity * RAYCAST_CHECKS, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
        _hits = new(capacity * RAYCAST_CHECKS, Allocator.Persistent);
    }

    private void CompleteBatch()
    {
        if (_batchPending)
        {
            _handle.Complete();
            _batchPending = false;
        }
    }

    private void ReleaseBatch()
    {
        CompleteBatch();
        if (_commands.IsCreated)
        {
            _commands.Dispose();
        }

        if (_hits.IsCreated)
        {
            _hits.Dispose();
        }
    }

    private void CreateCommands(NativeArray<RaycastCommand> raycastCommands, int enemyCount)
    {
        int sampleIndex = 0;
        _colliderSamples.Clear();

        int commands = 0;

        const float MinDist = 0.01f;
        const float Padding = 0.05f;

        for (int i = 0; i < enemyCount; i++)
        {
            var enemy = _enemies[i];
            var botTransform = enemy.Bot.Transform;

            Vector3 eyePosition = botTransform.EyePosition;
            Vector3 weaponFirePort = botTransform.WeaponData.FirePort;

            var parts = enemy.Vision.EnemyParts.PartsArray;

            for (int j = 0; j < parts.Length; j++)
            {
                var part = parts[j];

                SAINBodyPartRaycast raycastData = part.GetRaycast(_colliderSamples);
                Vector3 castPoint = raycastData.CastPoint;

                _samples[sampleIndex++] = raycastData;

#if SPT5
                Vector3 eyeDir = RayGeometry.Direction(eyePosition, castPoint, out float eyeMag, 1e-6f, 1f);
                Vector3 weaponDir = RayGeometry.Direction(weaponFirePort, castPoint, out float weaponMag, 1e-6f, 1f);
                float eyeDist = eyeMag > MinDist ? eyeMag : MinDist;
                float weaponDist = weaponMag > MinDist ? weaponMag : MinDist;
#else
                Vector3 eyeVec = castPoint - eyePosition;
                float eyeMag = eyeVec.magnitude;
                Vector3 eyeDir = eyeMag > 1e-6f ? (eyeVec / eyeMag) : Vector3.forward;
                float eyeDist = Mathf.Max(eyeMag, MinDist);

                Vector3 weaponVec = castPoint - weaponFirePort;
                float weaponMag = weaponVec.magnitude;
                Vector3 weaponDir = weaponMag > 1e-6f ? (weaponVec / weaponMag) : Vector3.forward;
                float weaponDist = Mathf.Max(weaponMag, MinDist);
#endif

                raycastCommands[commands++] = new RaycastCommand(eyePosition, eyeDir, _losParams, eyeDist + Padding);
                raycastCommands[commands++] = new RaycastCommand(eyePosition, eyeDir, _visParams, eyeDist + Padding);
                raycastCommands[commands++] = new RaycastCommand(weaponFirePort, weaponDir, _shootParams, weaponDist + Padding);
            }
        }
    }

    private void AnalyzeHits(NativeArray<RaycastHit> raycastHits, NativeArray<RaycastCommand> commands, int enemyCount)
    {
        float time = Time.time;
        int hits = 0;
        int sampleIndex = 0;
        _resolved.Clear();
        bool drawLineOfSight = SAINPlugin.LoadedPreset.GlobalSettings.General.Debug.Gizmos.DrawLineOfSightGizmos;

        for (int i = 0; i < enemyCount; i++)
        {
            var enemy = _enemies[i];
            var parts = enemy.Vision.EnemyParts.PartsArray;
            for (int j = 0; j < parts.Length; j++)
            {
                var part = parts[j];
                ref readonly var sample = ref _samples[sampleIndex++];
                var colliderType = sample.ColliderType;
                Vector3 castPoint = sample.CastPoint;

                if (drawLineOfSight)
                {
                    var cmd = commands[hits];
                    var hit = raycastHits[hits];

                    Vector3 from = cmd.from;

                    if (hit.collider == null)
                    {
                        DebugGizmos.DrawSphere(castPoint, 0.03f, Color.yellow, 0.2f);
                        DebugGizmos.DrawLine(from, castPoint, Color.green, 0.025f, 0.2f);
                    }
                }

                part.ApplyRaycastHits(
                    castPoint,
                    colliderType,
                    raycastHits[hits],
                    raycastHits[hits + 1],
                    raycastHits[hits + 2],
                    time,
                    _resolved
                );
                hits += RAYCAST_CHECKS;
            }
        }
    }

    private static int FindEnemies(HashSet<BotComponent> bots, List<Enemy> enemies, float currentTime)
    {
        enemies.Clear();
        int totalParts = 0;
        foreach (BotComponent bot in bots)
        {
            if (bot != null)
            {
                foreach (Enemy enemy in bot.EnemyController.EnemiesArray)
                {
                    if (enemy.ShallCheckLoS(currentTime))
                    {
                        enemies.Add(enemy);
                        totalParts += enemy.Vision.EnemyParts.PartsArray.Length;
                    }
                }
            }
        }

        return totalParts;
    }
}
