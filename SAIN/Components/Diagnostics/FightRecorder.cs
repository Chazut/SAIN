#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Comfort.Common;
using EFT;
using SAIN.Preset.Shared.Models;
using SAIN.SAINComponent.Classes.EnemyClasses;
using UnityEngine;
#if SPT5
using BepInEx.Unity.IL2CPP;
using SAIN.Helpers;
using SPTushonka.Common.Http;
#else
using BepInEx.Bootstrap;
using Newtonsoft.Json;
using SPT.Common.Http;
#endif

namespace SAIN.Components;

/// <summary>Fills one raid's FightLog from the game. Everything it knows comes from moments SAIN handles anyway, it looks nothing up by itself.</summary>
internal sealed class FightRecorder
{
    private readonly FightLog _log = new();
    private readonly object? _preset = SAINPlugin.LoadedPreset;
    private float _start = Time.time;
    private float _nextCheck;
    private bool _live;
    private bool _failed;
    private int _collections;
    private int _mostBots;
    private string _map = "unknown";
    private string _player = "";

    internal void Frame()
    {
        if (_live)
        {
            _log.Frame();
            return;
        }

        float now = Time.time;
        if (now < _nextCheck)
        {
            return;
        }

        _nextCheck = now + 1f;
        if (Singleton<AbstractGame>.Instance?.Status == GameStatus.Started)
        {
            _live = true;
            // Read now: the game may have thrown its world away by the time the raid is written.
            var world = Singleton<GameWorld>.Instance;
            _map = world?.LocationId ?? "unknown";
            _player = world?.MainPlayer?.Profile?.Nickname ?? "";
            _collections = GC.CollectionCount(0);
            if (_log.Fights.Count == 0)
            {
                _start = now;
            }
        }
    }

    internal void Seen(Enemy enemy, float now)
    {
        if (_failed)
        {
            return;
        }

        try
        {
            now -= _start;
            var fight = FightLog.Current(enemy.LoggedFight, now) ?? Open(enemy, now);
            if (fight == null)
            {
                return;
            }

            if (fight.Seen < 0f)
            {
                fight.Seen = now;
                fight.InSight = enemy.InLineOfSight ? enemy.Events.OnEnemyLineOfSightChanged.TimeSinceTrue : -1f;
            }

            fight.Last = now;
        }
        catch (Exception ex)
        {
            Fail(ex);
        }
    }

    internal void Shot(BotComponent bot)
    {
        if (_failed)
        {
            return;
        }

        try
        {
            var enemy = bot.ManualShoot?.ObservedShotTarget ?? bot.GoalEnemy;
            if (enemy == null)
            {
                return;
            }

            float now = Time.time - _start;
            var fight = FightLog.Current(enemy.LoggedFight, now) ?? Open(enemy, now);
            if (fight != null)
            {
                FightLog.Shot(fight, now, enemy.RealDistance, enemy.IsVisible);
            }
        }
        catch (Exception ex)
        {
            Fail(ex);
        }
    }

    internal void Hit(Enemy enemy, EBodyPart part, int fire, float damage)
    {
        if (!_failed && FightLog.Current(enemy.LoggedFight, Time.time - _start) is { } fight)
        {
            FightLog.Hit(fight, Time.time - _start, (int)part, fire, damage);
        }
    }

    internal void Death(string victim, string? killer, EBodyPart part, int fire, float damage)
    {
        if (!_failed)
        {
            _log.Death(victim, killer, Time.time - _start, (int)part, fire, damage);
        }
    }

    private BotFight? Open(Enemy enemy, float now)
    {
        var bot = enemy.Bot;
        var fight = _log.Open(bot.ProfileId, enemy.EnemyProfileId, now);
        enemy.LoggedFight = fight;
        if (fight == null)
        {
            return null;
        }

        var profile = bot.Info.Profile;
        fight.Role = profile.WildSpawnType.ToString();
        fight.Difficulty = profile.BotDifficulty.ToString();
        fight.Personality = bot.Info.Personality.ToString();
        fight.Weapon = bot.Info.WeaponInfo.EWeaponClass + " " + bot.Info.WeaponInfo.Caliber;
        fight.Health = bot.Memory.Health.HealthStatus.ToString();
        fight.Enemy = enemy.IsAI ? enemy.EnemyPlayer.Profile?.Info?.Settings?.Role.ToString() ?? "bot" : "player";
        fight.Distance = enemy.RealDistance;
        fight.Angle = Vector3.Angle(bot.LookDirection, enemy.EnemyPosition - bot.Position);
        fight.Heard = enemy.Heard;
        int bots = GameWorldComponent.Instance?.SAINBotController?.Bots?.Count ?? 0;
        if (bots > _mostBots)
        {
            _mostBots = bots;
        }

        return fight;
    }

    private void Fail(Exception ex)
    {
        _failed = true;
        Logger.LogWarning("SAIN fight log stopped for this raid: " + ex.Message);
    }

    /// <summary>Raid over: read what only the main thread may read, then write the zip somewhere else.</summary>
    internal void Finish(GameWorldComponent world)
    {
        // A Fika guest has no bots of its own, the host or headless sends the zip.
        if (!_live || _log.Fights.Count == 0)
        {
            return;
        }

        try
        {
            var preset = SAINPlugin.LoadedPreset;
            var tactics = SAIN.Preset.Server.ServerConfigClient.Tactics;
            var controller = world.SAINBotController;
            var raid = new FightLog.Raid
            {
                Map = DebugZips.MapName(_map),
                Preset = preset.Info.IsCustom ? "custom, made from " + preset.Info.BaseSAINDifficulty : preset.Info.Name,
                Tactics =
                    tactics == null ? "unknown"
                    : tactics.Name == tactics.Base ? tactics.Name
                    : "custom, made from " + tactics.Base,
                Sain = Preset.Shared.SAINVersionInfo.SAINFullVersion,
                Build = typeof(FightRecorder).Module.ModuleVersionId.ToString("N").Substring(0, 8),
                Spt = typeof(RequestHandler).Assembly.GetName().Version?.ToString() ?? "unknown",
                RaidClock = controller?.TimeVision?.DateTime is { } clock
                    ? $"{clock.Hour:00}:{clock.Minute:00}, {controller.TimeVision.TimeOfDay.ToString().ToLowerInvariant()}"
                    : "unknown",
                EndedUtc = DateTime.UtcNow,
                Host = SAIN.Preset.Server.ServerConfigClient.ProfileName ?? _player,
                HostKind =
                    Application.isBatchMode || Loaded(AssemblyInfoClass.FikaHeadlessGUID) ? "Fika headless"
                    : Loaded(AssemblyInfoClass.FikaGUID) ? "Fika"
                    : "no Fika",
                Seconds = Time.time - _start,
                MostBots = _mostBots,
                Collections = GC.CollectionCount(0) - _collections,
                PresetChanged = !ReferenceEquals(_preset, preset),
                Mods = Mods(),
                Private = [Environment.UserName, Environment.MachineName, _player],
                Settings = () => Settings(preset),
            };
            Task.Run(() => Send(raid));
        }
        catch (Exception ex)
        {
            Fail(ex);
        }
    }

    /// <summary>To the server, where the web page offers it. If that fails it stays in BepInEx/SAIN/Debug.</summary>
    private async Task Send(FightLog.Raid raid)
    {
        try
        {
            string name = DebugZips.FileName(raid.Map, raid.Host, raid.EndedUtc, _log.Code);
            var zip = _log.Zip(raid);
            string problem;
            try
            {
                var upload = new DebugZipUpload { Name = name, Data = Convert.ToBase64String(zip) };
#if SPT5
                string answer = await RequestHandler.PostJsonAsync(DebugZips.Route, SAINJson.Serialize(upload));
#else
                string answer = await RequestHandler.PostJsonAsync(DebugZips.Route, JsonConvert.SerializeObject(upload));
#endif
                if (answer?.Contains("true") == true)
                {
                    Logger.LogInfo($"[SAIN] Debug zip {name} is on the server ({zip.Length / 1000} KB).");
                    return;
                }

                problem = "the server didn't take it";
            }
            catch (Exception ex)
            {
                problem = ex.Message;
            }

            DebugZips.Save(Path.Combine(BepInEx.Paths.BepInExRootPath, "SAIN", "Debug"), name, zip);
            Logger.LogWarning($"[SAIN] Debug zip {name} is in BepInEx/SAIN/Debug, sending it failed: {problem}");
        }
        catch (Exception ex)
        {
            Logger.LogWarning("[SAIN] No debug zip for this raid: " + ex.Message);
        }
    }

    private static bool Loaded(string guid)
    {
#if SPT5
        return IL2CPPChainloader.Instance.Plugins.ContainsKey(guid);
#else
        return Chainloader.PluginInfos.ContainsKey(guid);
#endif
    }

    private static string[] Mods()
    {
#if SPT5
        var plugins = IL2CPPChainloader.Instance.Plugins.Values;
#else
        var plugins = Chainloader.PluginInfos.Values;
#endif
        return plugins.Select(p => p.Metadata.Name + " " + p.Metadata.Version).OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    /// <summary>The numbers this raid ran on, for the bot types and personalities in it.</summary>
    private string Settings(Preset.SAINPresetClass preset)
    {
        var roles = new HashSet<string>(_log.Fights.Select(f => f.Role));
        var people = new HashSet<string>(_log.Fights.Select(f => f.Personality));
        var all = new Dictionary<string, object>
        {
            ["global"] = preset.GlobalSettings,
            ["bots"] = preset
                .BotSettings.SAINSettings.Where(s => roles.Contains(s.Key.ToString()))
                .ToDictionary(s => s.Key.ToString(), s => (object)s.Value),
            ["personalities"] = preset
                .PersonalityManager.PersonalityDictionary.Where(p => people.Contains(p.Key.ToString()))
                .ToDictionary(p => p.Key.ToString(), p => (object)p.Value),
        };
#if SPT5
        return SAINJson.Serialize(all);
#else
        return JsonConvert.SerializeObject(all);
#endif
    }
}
