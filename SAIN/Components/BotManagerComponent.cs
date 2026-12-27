using System;
using System.Collections.Generic;
using Comfort.Common;
using EFT;
using EFT.EnvironmentEffect;
using SAIN.BotController.Classes;
using SAIN.Components.BotController;
using SAIN.Components.BotControllerSpace.Classes;
using UnityEngine;

namespace SAIN.Components;

public class BotManagerComponent : MonoBehaviour
{
#if SPT5
    // SPT 5.0: injected IL2CPP type; Il2CppInterop builds the managed side through this constructor.
    public BotManagerComponent(System.IntPtr pointer)
        : base(pointer) { }

#endif
    public static BotManagerComponent Instance
    {
        get { return ActiveRaidOwner<BotManagerComponent>.Current; }
    }

    private bool _disposing;

    public Dictionary<string, BotComponent> Bots
    {
        get { return BotSpawnController.Bots; }
    }

    public GameWorld GameWorld
    {
        get { return SAINGameWorld.GameWorld; }
    }

#if SPT5
    // SPT 5.0: interop-interface-typed members make Il2CppInterop's class injection throw (NRE in ConvertMethodInfo);
    // keep this one managed-only.
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
#endif
    public IBotGame BotGame
    {
        get { return Singleton<IBotGame>.Instance; }
    }

    public GlobalEventDispatcher BotEventHandler
    {
        get { return BindEventHandler(); }
    }

    private GlobalEventDispatcher _eventHandler;

    private GlobalEventDispatcher BindEventHandler()
    {
        if (_disposing || GrenadeController == null)
        {
            return null;
        }

        var current = Singleton<GlobalEventDispatcher>.Instance;
#if SPT5
        if (!GameIdentity.Same(current, _eventHandler))
#else
        if (!ReferenceEquals(current, _eventHandler))
#endif
        {
            if (!ReferenceEquals(_eventHandler, null))
            {
                GrenadeController.UnSubscribe(_eventHandler);
            }

            _eventHandler = current;
            if (current != null)
            {
                GrenadeController.Subscribe(current);
            }
        }

        return current;
    }

#if SPT5
    // SPT 5.0: managed-only members (HideFromIl2Cpp) keep class injection from tripping on SAIN's own injected types.
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
#endif
    public GameWorldComponent SAINGameWorld { get; private set; }
    public BotsController DefaultController { get; set; }

    public BotSpawner BotSpawner
    {
        get { return _spawner; }
        set
        {
            BotSpawnController.Subscribe(value);
            _spawner = value;
        }
    }

    private BotSpawner _spawner;

    public GrenadeController GrenadeController { get; private set; }
    public BotJobsClass BotJobs { get; private set; }
    public BotExtractManager BotExtractManager { get; private set; }
    public TimeClass TimeVision { get; private set; }
    public SAINWeatherClass WeatherVision { get; private set; }
    public BotSpawnController BotSpawnController { get; private set; }
    public BotSquads BotSquads { get; private set; }
    public BotHearingClass BotHearing { get; private set; }

    public void PlayerEnviromentChanged(string profileID, IndoorTrigger trigger)
    {
        SAINGameWorld.PlayerTracker.GetPlayerComponent(profileID)?.AIData.PlayerLocation.UpdateEnvironment(trigger);
    }

#if SPT5
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
#endif
    public void Activate(GameWorldComponent gameWorldComp)
    {
        ActiveRaidOwner<BotManagerComponent>.Set(this);
        SAINGameWorld = gameWorldComp;
        BotSpawnController = new BotSpawnController(this);
        BotExtractManager = new BotExtractManager(this);
        TimeVision = new TimeClass(this);
        WeatherVision = new SAINWeatherClass(this);
        BotSquads = new BotSquads(this);
        BotHearing = new BotHearingClass(this);
        BotJobs = new BotJobsClass(this);
        GrenadeController = new GrenadeController(this);
        BindEventHandler();
    }

    public void ManualUpdate(float currentTime, float deltaTime)
    {
        BindEventHandler();
        BotSpawnController.ManualUpdate(currentTime, deltaTime);
        BotExtractManager.Update(currentTime, deltaTime);
        TimeVision.Update(currentTime, deltaTime);
        WeatherVision.Update(currentTime, deltaTime);
        BotSquads.Update(currentTime, deltaTime);

        HashSet<BotComponent> BotsArray = BotSpawnController.SAINBots;
        foreach (BotComponent BotComponent in BotsArray)
        {
#if SPT5
            if (BotComponent == null)
            {
                continue;
            }
            // SPT 5.0: a native exception (Il2CppException) thrown inside one bot's update used to unwind through
            // DoWorldTick and skip every bot after it that frame. Contain it to the bot, log each kind once.
            try
#else
            if (BotComponent != null)
#endif
            {
                using (RaidTimings.Measure(RaidPhase.Bots))
                    BotComponent.ManualUpdate(currentTime, deltaTime);
            }
#if SPT5
            catch (System.Exception ex)
            {
                string key = ex.GetType().Name + ex.Message;
                if (_botUpdateFaults.Add(key))
                {
                    Logger.LogError($"[{BotComponent.name}] bot update failed (logged once per kind): {ex}");
                }
            }
        }
    }

    private static readonly HashSet<string> _botUpdateFaults = [];
#else
        }
    }
#endif

    public void Dispose()
    {
        ReleaseRaid(true);
    }

    private void OnDestroy()
    {
        ReleaseRaid(false);
    }

    private void ReleaseRaid(bool destroyComponent)
    {
        if (_disposing)
        {
            return;
        }

        _disposing = true;
        ActiveRaidOwner<BotManagerComponent>.Release(this);
        try
        {
            StopAllCoroutines();
            // The property getter subscribes when accessed. Only detach a dispatcher we actually used.
            if (_eventHandler != null)
            {
                GrenadeController?.UnSubscribe(_eventHandler);
            }

            _eventHandler = null;
            BotJobs?.Dispose();
        }
        catch (Exception ex)
        {
            Logger.LogError($"Dispose SAIN BotController Error: {ex}");
        }

        try
        {
            BotSpawnController?.Dispose();
        }
        finally
        {
            BotSquads?.Dispose();
            ActiveRaidOwner<SAINWeatherClass>.Release(WeatherVision);
            if (destroyComponent)
            {
                Destroy(this);
            }
        }
    }

#if SPT5
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
#endif
    public bool GetSAIN(BotOwner botOwner, out BotComponent bot)
    {
        bot = BotSpawnController.GetSAIN(botOwner);
        return bot != null;
    }
}
