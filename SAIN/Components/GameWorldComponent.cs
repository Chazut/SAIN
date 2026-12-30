using System;
using System.Collections;
using System.Collections.Generic;
using EFT;
using EFT.Ballistics;
using EFT.Game.Spawning;
using EFT.InventoryLogic;
using SAIN.Components.PlayerComponentSpace;
using SAIN.Helpers;
using SAIN.SAINComponent.Classes.EnemyClasses;
using UnityEngine;
#if SPT5
using SAIN.SAINComponent.Classes.Tactics;
#endif

namespace SAIN.Components;

public class GameWorldComponent : MonoBehaviour
{
#if SPT5
    // SPT 5.0: injected IL2CPP type; Il2CppInterop builds the managed side through this constructor.
    public GameWorldComponent(System.IntPtr pointer)
        : base(pointer) { }
#endif
    private readonly RaidCpuCapture _cpuCapture = new();
    private RaidTimings _timings;
    internal FightRecorder FightRecorder { get; private set; }
    internal int? LastTickFrame { get; set; }

    public TacticalRaidJournal TacticalJournal { get; } = new();
#if SPT5
    internal DoorReservationGroups DoorBoards { get; } = new();
    internal Dictionary<string, DoorMedicalReceipt> MedicalReceipts { get; } = new();
    internal DoorSupportOperation.Positions DoorSupportPositions { get; } = new();
#else
    internal SAINComponent.Classes.Tactics.DoorSupportOperation.Positions DoorSupportPositions { get; } = new();
#endif

    public static bool TryGetPlayerComponent(IPlayer Player, out PlayerComponent PlayerComponent)
    {
        if (Player == null)
        {
            //Logger.LogError("Player Null");
            PlayerComponent = null;
            return false;
        }

        PlayerSpawnTracker PlayerTracker = Instance?.PlayerTracker;
        if (PlayerTracker == null)
        {
            //Logger.LogError("GameWorld Component Null, can't get Player Component");
            PlayerComponent = null;
            return false;
        }

        PlayerComponent = PlayerTracker.GetPlayerComponent(Player);
        return PlayerComponent != null;
    }

    public void RegisterShot(Player Player, Shot Bullet, Item Weapon)
    {
        if (TryGetPlayerComponent(Player, out PlayerComponent PlayerComponent))
        {
            StartCoroutine(TrackBullet(PlayerComponent, Bullet));
            //var OtherPlayerData = PlayerComponent.OtherPlayersData.DataHashSet;
            //Vector3 PlayerLookDir = PlayerComponent.LookDirection;
            //
            //// Add any other AI Controlled players that are in the direction this shot is going
            //_tempOtherPlayerCache.AddRange(from Data in OtherPlayerData
            //                               let OtherPlayerDirNormal = Data.DistanceData.DirectionNormal
            //                               let BotPlayerComponent = Data.PlayerComponent
            //                               where BotPlayerComponent != null && BotPlayerComponent.IsAI && BotPlayerComponent.IsActive && Vector3.Dot(OtherPlayerDirNormal, PlayerLookDir) > 0.75f
            //                               select Data);
            //
            //if (_tempOtherPlayerCache.Count > 0)
            //{
            //    List<OtherPlayerData> RelevantPlayers = [];
            //    RelevantPlayers.AddRange(_tempOtherPlayerCache);
            //    _tempOtherPlayerCache.Clear();
            //    ActiveBullets.Add(new(Bullet, PlayerComponent, RelevantPlayers));
            //}
        }
    }

    private IEnumerator TrackBullet(PlayerComponent Player, Shot Bullet)
    {
        var OtherPlayerData = Player.OtherPlayersData.DataDictionary;
        Vector3 PlayerLookDir = Player.LookDirection;

        List<OtherPlayerData> PlayersToCheck = [];
        foreach (var Data in OtherPlayerData)
        {
            OtherPlayerData data = Data.Value;
            PlayerComponent PlayerComponent = data.OtherPlayerComponent;
            if (
                PlayerComponent?.IsAI == true
                && PlayerComponent.IsActive
                && Vector3.Dot(data.DistanceData.DirectionNormal, PlayerLookDir) > 0.75f
            )
            {
                PlayersToCheck.Add(data);
            }
        }

        const float MaxFlyByDist = 10f;

        if (PlayersToCheck.Count > 0)
        {
            // A bullet covers many meters a frame, so check the whole stretch travelled since the last one.
            Vector3 StartPosition = Bullet.StartPosition;
            Vector3 LastPosition = StartPosition;
            // Shots are pooled: a new start position means this one was recycled for another round.
            while (Player?.IsActive == true && PlayersToCheck.Count > 0 && Bullet.StartPosition == StartPosition)
            {
                // Read before checking, so the last stretch of a finished shot (the one that hit) still counts.
                bool Finished = Bullet.IsShotFinished;
                Vector3 BulletPosition = BulletFlyBy.EndOfStretch(
                    Finished,
                    Bullet.HasAchievedTarget,
                    Bullet.HitPoint,
                    Bullet.CurrentPosition
                );
                //DebugGizmos.Sphere(BulletPosition, 0.3f, Color.red, true, 3.0f);
                //DebugGizmos.Line(BulletPosition, LastPosition, Color.red, 0.05f, true, 3, true);

                for (int i = PlayersToCheck.Count - 1; i >= 0; i--)
                {
                    OtherPlayerData Data = PlayersToCheck[i];
                    if (Data?.OtherPlayerComponent?.IsActive == false)
                    {
                        PlayersToCheck.RemoveAt(i);
                        continue;
                    }

                    Vector3 HeadPosition = Data.OtherPlayerComponent.Transform.HeadData.HeadPosition;
                    if (
                        BulletFlyBy.TryGetMiss(LastPosition, BulletPosition, HeadPosition, Finished, out float MissDistance)
                        && MissDistance < MaxFlyByDist
                    )
                    {
                        Data.OtherPlayerComponent.RegisterFlyBy(Player, Bullet, MissDistance);
                        PlayersToCheck.RemoveAt(i);
                        continue;
                    }
                }

                if (Finished)
                {
                    break;
                }

                LastPosition = BulletPosition;
                yield return null;
            }
        }
    }

    public static GameWorldComponent Instance
    {
        get { return ActiveRaidOwner<GameWorldComponent>.Current; }
    }

    internal RaidBotEligibility BotEligibility { get; } = new();
    internal SAINComponent.Classes.Decision.CombatFearHistory FearHistory { get; } = new();

    private SceneExposure _exposure;
    private float _exposureRetry;

    internal SceneExposure RequestExposure()
    {
        return _exposure ??= new SceneExposure();
    }

    private void TickExposure(float now)
    {
        if (_exposure == null || now < _exposureRetry)
        {
            return;
        }

        if (!SAINPlugin.LoadedPreset.GlobalSettings.General.TacticalEnvironment.LightBasedDetection)
        {
            _exposure.EndRaid();
            _exposure = null;
            return;
        }

        try
        {
            _exposure.RefreshFixtures(now);
            _exposure.MeasurePendingAi(now);
        }
        catch (Exception ex)
        {
            _exposure.Reset();
            _exposureRetry = now + 30f;
            Logger.LogWarning("Local lighting unavailable: " + ex.Message);
        }
    }

    private bool _disposing;

    public GameWorld GameWorld { get; private set; }
    public PlayerSpawnTracker PlayerTracker { get; private set; }
    public BotManagerComponent SAINBotController { get; private set; }
    public Extract.ExtractFinderComponent ExtractFinder { get; private set; }
    public DoorHandler Doors { get; private set; }
    public LocationClass Location { get; private set; }
    public SpawnPointMarker[] SpawnPointMarkers { get; private set; }
    public JobManager JobManager { get; private set; }

    public void WorldTick(float deltaTime)
    {
        RaidTimings.Sync(ref _timings, Logger.DebugEnabled, TacticalJournal.Raid);
        using var world = RaidTimings.Measure(RaidPhase.World);
        TacticalJournal.UpdateLocation(GameWorld?.LocationId, TacticalJournal.LocalProfile ?? GameWorld?.MainPlayer?.ProfileId);
        _cpuCapture.Tick(SAINPlugin.LoadedPreset?.GlobalSettings.General.CaptureTacticalCpu == true, TacticalJournal.Raid);
        float currentTime = Time.time;
        ManualUpdate(currentTime, deltaTime);
        using (RaidTimings.Measure(RaidPhase.Controller))
            SAINBotController.ManualUpdate(currentTime, deltaTime);
    }

    protected void ManualUpdate(float CurrentTime, float DeltaTime)
    {
        if (_activated)
        {
            TickExposure(CurrentTime);
            ExtractFinder.ManualUpdate(CurrentTime, DeltaTime);
            Doors.ManualUpdate(CurrentTime, DeltaTime);
            Location.ManualUpdate(CurrentTime, DeltaTime);
            findSpawnPointMarkers();
            HashSet<PlayerComponent> players = PlayerTracker?.AlivePlayerArray;
            if (players != null && players.Count > 0)
            {
                using var playerTick = RaidTimings.Measure(RaidPhase.Players);
                foreach (PlayerComponent Player in players)
                {
                    if (Player != null)
                    {
                        Player.ManualUpdate(CurrentTime, DeltaTime);
                    }
                }

                using (RaidTimings.Measure(RaidPhase.Sound))
                    TickSoundCaches(players, CurrentTime);
            }
        }
    }

    private const float _Sounds_PlayerCache_Interval = 1f / 30f;
    private const float _Sounds_BotCache_Interval = 1f / 15f;

    protected void TickSoundCaches(HashSet<PlayerComponent> PlayerComponents, float CurrentTime)
    {
        if (_Sounds_PlayerCache_Time < CurrentTime)
        {
            _Sounds_PlayerCache_Time = CurrentTime + _Sounds_PlayerCache_Interval;

            foreach (PlayerComponent Player in PlayerComponents)
            {
                if (Player != null)
                {
                    UpdatePlayerSoundCache(Player);
                }
            }
        }

        if (_Sounds_BotCache_Time < CurrentTime)
        {
            _Sounds_BotCache_Time = CurrentTime + _Sounds_BotCache_Interval;

            foreach (var playerComponent in PlayerComponents)
            {
                BotComponent Bot = playerComponent?.BotComponent;
                if (Bot != null && Bot.BotOwner?.BotState == EBotState.Active)
                {
                    Bot.Hearing.HearingInput.ProcessAISoundCache();
                }
            }
        }
    }

    protected static void UpdatePlayerSoundCache(PlayerComponent Player)
    {
        List<SoundEvent> events = Player.AISoundCachedEvents;
        if (events.Count != 0 && Player.IsActive)
        {
            foreach (OtherPlayerData OtherPlayerData in Player.OtherPlayersData.DataHashSet)
            {
                PlayerComponent OtherPlayer = OtherPlayerData?.OtherPlayerComponent;
                if (OtherPlayer != null && OtherPlayer.IsActive && OtherPlayer.IsSAINBot)
                {
                    BotComponent Bot = OtherPlayer.BotComponent;
                    if (Bot != null && Bot.BotOwner?.BotState == EBotState.Active)
                    {
                        bool InFootstepRadius = OtherPlayerData.IsInHearingRadius_Footsteps;
                        bool InGunfireRadius = OtherPlayerData.IsInHearingRadius_GunFire;
                        float Distance = OtherPlayerData.DistanceData.Distance;
                        foreach (var soundEvent in events)
                        {
                            bool isGunshot = soundEvent.IsGunShot;
                            if (isGunshot && !InGunfireRadius)
                            {
                                continue;
                            }

                            if (!isGunshot && !InFootstepRadius)
                            {
                                continue;
                            }

                            OtherPlayer.BotComponent?.Hearing.HearingInput.CheckAddSoundToCache(soundEvent, Distance);
                        }
                    }
                }
            }
        }

        events.Clear();
        Player.SoundController?.DispatchAiMovement();
    }

    private void findSpawnPointMarkers()
    {
        if ((SpawnPointMarkers != null) || (Camera.main == null))
        {
            return;
        }

        SpawnPointMarkers = UnityEngine.Object.FindObjectsOfType<SpawnPointMarker>();

#if DEBUG
        if (SAINPlugin.DebugMode)
        {
            Logger.LogInfo($"Found {SpawnPointMarkers.Length} spawn point markers");
        }
#endif
    }

    public List<Vector3> GetAllSpawnPointPositionsOnNavMesh()
    {
        if (SpawnPointMarkers == null)
        {
            return [];
        }

        List<Vector3> spawnPointPositions = [];
        foreach (SpawnPointMarker spawnPointMarker in SpawnPointMarkers)
        {
            // Try to find a point on the NavMesh nearby the spawn point
            Vector3? spawnPointPosition = NavMeshHelpers.GetNearbyNavMeshPoint(spawnPointMarker.Position, 2);
            if (spawnPointPosition.HasValue && !spawnPointPositions.Contains(spawnPointPosition.Value))
            {
                spawnPointPositions.Add(spawnPointPosition.Value);
            }
        }

        return spawnPointPositions;
    }

    public void Activate(BotsController botsController)
    {
        SAINBotController.DefaultController = botsController;
        SAINBotController.BotSpawner = botsController.BotSpawner;
        _activated = true;
        JobManager.Start();
        // StartCoroutine(CalcPathsJobs());
    }

    private bool _activated = false;

    public void Init(GameWorld gameWorld, BotManagerComponent sainBotController)
    {
        ActiveRaidOwner<GameWorldComponent>.Set(this);
        GameWorld = gameWorld;
        if (GameWorld == null)
        {
#if DEBUG
            Logger.LogWarning("GameWorld Null, cannot Init SAIN Gameworld! Check 2. Disposing Component...");
#endif
            DestroyComponent();
            return;
        }

        TacticalJournal.UpdateLocation(gameWorld.LocationId, gameWorld.MainPlayer?.ProfileId);
        FightRecorder = SAIN.Preset.Server.ServerConfigClient.SaveDebugZips ? new FightRecorder() : null;
        SAINBotController = sainBotController;
        PlayerTracker = new PlayerSpawnTracker(this);
        Doors = new DoorHandler(this);
        Location = new LocationClass(this);
        ExtractFinder = this.GetOrAddComponent<Extract.ExtractFinderComponent>();
        JobManager = new JobManager(this);

        try
        {
            EFTCoreSettings.UpdateCoreSettings();
        }
        catch (Exception e)
        {
            Logger.LogError(e);
        }

        //Logger.LogDebug("SAIN GameWorld Created.");

        Doors.Init();
        Location.Init();
    }

    public void DestroyComponent()
    {
        if (_disposing)
        {
            return;
        }

        _disposing = true;
        FightRecorder?.Finish(this);
        FightRecorder = null;
        if (ReferenceEquals(Instance, this))
        {
            SAINComponent.Classes.Tactics.SquadCombatClass.ClearStatic();
        }

        Interop.GasIntegration.EndRaid(this);
        ActiveRaidOwner<GameWorldComponent>.Release(this);
        _exposure?.EndRaid();
        _exposure = null;
        BotEligibility.Clear();
        try
        {
            SAINBotController?.Dispose();
        }
        catch (Exception e)
        {
            Logger.LogError($"Dispose GameWorld BotManager Error: {e}");
        }

        try
        {
            DisposePart(() => PlayerTracker?.Dispose());
            DisposePart(_cpuCapture.Dispose);
            DisposePart(() => _timings?.Dispose());
            DisposePart(() => SAIN.SAINComponent.Classes.Decision.CombatEscortIdentities.ClearWorld(this));
            DisposePart(() => Doors?.Dispose());
            DisposePart(() => Location?.Dispose());
            DisposePart(() => JobManager?.Dispose());
        }
        finally
        {
            DisposePart(TacticalJournal.Dispose);
        }

        StopAllCoroutines();
        Destroy(this);

        void DisposePart(Action dispose)
        {
            try
            {
                dispose();
            }
            catch (Exception ex)
            {
                Logger.LogError($"Dispose GameWorld Component Error: {ex}");
            }
        }
    }

    private float _Sounds_PlayerCache_Time;
    private float _Sounds_BotCache_Time;
}
