#if SPT5
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Comfort.Common;
using EFT;
using SAIN.Components;
using SAIN.Preset.Shared.Enums;
using UnityEngine;

namespace SAIN.Plugin;

/// <summary>
/// Dev-only measurement of SAIN's combat decision churn, reloads and friendly-fire blocks. On only while
/// BepInEx/config/SAIN.decisionstats.txt exists (checked at raid start). Logs a "[SAIN stats]" summary every 60 s:
/// solo decision changes per combat minute, the commonest changes, reload starts and how they ended (bullets gained or
/// not, cancelled), and time spent with a friend in the line of fire. Costs nothing when the file is missing.
/// </summary>
public static class DecisionStats
{
    private const float SummaryEvery = 60f;

    private sealed class BotState
    {
        public string Name;
        public float CombatSeconds;
        public int Changes;
        public float LastTick;
        public bool Reloading;
        public float ReloadStart;
        public int BulletsAtStart;
        public int LastBullets = -1;
        public bool SainStarted;
        public bool CancelCounted;
        public float BlockedSeconds;
    }

    private static IntPtr _world;
    private static bool _on;
    private static float _nextSummary;
    private static readonly Dictionary<IntPtr, BotState> Bots = new();
    private static readonly Dictionary<(ECombatDecision, ECombatDecision), int> Pairs = new();
    private static int _noGainLogged, _shortSpells, _shortGrenade;
    private static int _reloadStarts, _reloadSain, _reloadGained, _reloadNoGain, _reloadCancelled, _reloadShort, _reloadLong;
    private static float _reloadSeconds;
    private static int _holds, _sidesteps, _sidestepFails;

    public static bool On
    {
        get
        {
            CheckWorld();
            return _on;
        }
    }

    private static int _checkedFrame = -1;

    private static void CheckWorld()
    {
        if (Time.frameCount == _checkedFrame)
        {
            return;
        }
        _checkedFrame = Time.frameCount;
        var world = Singleton<GameWorld>.Instance;
        IntPtr ptr = world == null ? IntPtr.Zero : world.Pointer;
        if (ptr == _world)
        {
            return;
        }
        if (_on && _world != IntPtr.Zero)
        {
            Summary("raid end");
        }
        _world = ptr;
        _on = ptr != IntPtr.Zero && File.Exists(Path.Combine(BepInEx.Paths.ConfigPath, "SAIN.decisionstats.txt"));
        Bots.Clear();
        Pairs.Clear();
        _noGainLogged = _shortSpells = _shortGrenade = 0;
        _reloadStarts = _reloadSain = _reloadGained = _reloadNoGain = _reloadCancelled = _reloadShort = _reloadLong = 0;
        _reloadSeconds = 0f;
        _holds = _sidesteps = _sidestepFails = 0;
        _nextSummary = Time.time + SummaryEvery;
        if (_on)
        {
            SAINPlugin.Log.LogInfo("[SAIN stats] on for this raid");
        }
    }

    private static BotState Get(BotComponent bot)
    {
        IntPtr key = bot.BotOwner.Pointer;
        if (!Bots.TryGetValue(key, out var s))
        {
            s = new BotState { Name = bot.BotOwner.Profile?.Nickname ?? "?", LastTick = Time.time };
            Bots[key] = s;
        }
        return s;
    }

    /// <summary>Every decision tick (10 Hz) of an active SAIN bot.</summary>
    public static void Tick(BotComponent bot)
    {
        if (!On)
        {
            return;
        }
        var s = Get(bot);
        float now = Time.time;
        float dt = Math.Min(now - s.LastTick, 0.5f);
        s.LastTick = now;
        var decision = bot.Decision.CurrentCombatDecision;
        if (decision != ECombatDecision.None)
        {
            s.CombatSeconds += dt;
        }
        if (
            (decision == ECombatDecision.StandAndShoot || decision == ECombatDecision.ShootDistantEnemy)
            && bot.FriendlyFire.FriendlyFireStatus == FriendlyFireStatus.FriendlyBlock
        )
        {
            s.BlockedSeconds += dt;
        }

        var reload = bot.BotOwner.WeaponManager?.Reload;
        if (reload == null)
        {
            return;
        }
        bool reloading = reload.Reloading;
        int bullets = Bullets(reload);
        if (reloading && !s.Reloading)
        {
            s.ReloadStart = now;
            // The previous tick's count: a reload swaps the magazine in the same tick it starts, so the count read
            // now is often already the new magazine's.
            s.BulletsAtStart = s.LastBullets >= 0 ? s.LastBullets : bullets;
            _reloadStarts++;
        }
        else if (!reloading && s.Reloading)
        {
            float took = now - s.ReloadStart;
            _reloadSeconds += took;
            if (took < 0.5f)
            {
                _reloadShort++;
            }
            if (took > 6f)
            {
                _reloadLong++;
            }
            if (Bullets(reload) > s.BulletsAtStart)
            {
                _reloadGained++;
            }
            else
            {
                _reloadNoGain++;
                if (_noGainLogged < 15)
                {
                    _noGainLogged++;
                    int max;
                    try
                    {
                        max = reload.MaxBulletCount;
                    }
                    catch
                    {
                        max = -2;
                    }
                    string weapon;
                    try
                    {
                        weapon = bot.BotOwner.WeaponManager.CurrentWeapon?.ShortName?.Localized() ?? "none";
                    }
                    catch
                    {
                        weapon = "?";
                    }
                    SAINPlugin.Log.LogInfo($"[SAIN stats] reload gained none: {bot.BotOwner.Profile.Nickname} {weapon} bullets {s.BulletsAtStart}->{Bullets(reload)} of {max}, {took:0.0} s, {(s.SainStarted ? "SAIN" : "vanilla")} started, decision {bot.Decision.CurrentCombatDecision}");
                }
            }
            s.SainStarted = false;
            s.CancelCounted = false;
        }
        s.Reloading = reloading;
        s.LastBullets = bullets;

        if (now > _nextSummary)
        {
            _nextSummary = now + SummaryEvery;
            Summary("so far");
        }
    }

    private static int Bullets(BotReload reload)
    {
        try
        {
            return reload.BulletCount;
        }
        catch
        {
            return -1;
        }
    }

    public static void SoloChange(BotComponent bot, ECombatDecision from, ECombatDecision to)
    {
        if (!On || from == ECombatDecision.None || to == ECombatDecision.None)
        {
            return;
        }
        Get(bot).Changes++;
        // how long the decision being left lasted: under 1 s is a flip, not a plan
        if (bot.Decision.TimeSinceChangeDecision < 1f)
        {
            _shortSpells++;
            if (from == ECombatDecision.AvoidGrenade)
            {
                _shortGrenade++;
            }
        }
        Pairs.TryGetValue((from, to), out int n);
        Pairs[(from, to)] = n + 1;
    }

    public static void SainReload(BotComponent bot)
    {
        if (!On)
        {
            return;
        }
        _reloadSain++;
        Get(bot).SainStarted = true;
    }

    // Called every tick past SAIN's 8 s limit (its cancel does nothing), so count each reload once.
    public static void ReloadCancelled(BotComponent bot)
    {
        if (!On)
        {
            return;
        }
        var s = Get(bot);
        if (!s.CancelCounted)
        {
            s.CancelCounted = true;
            _reloadCancelled++;
        }
    }

    public static void Held()
    {
        if (On)
        {
            _holds++;
        }
    }

    public static void Sidestep(bool moved)
    {
        if (!On)
        {
            return;
        }
        if (moved)
        {
            _sidesteps++;
        }
        else
        {
            _sidestepFails++;
        }
    }

    private static void Summary(string when)
    {
        float combat = 0f, blocked = 0f;
        int changes = 0;
        foreach (var s in Bots.Values)
        {
            combat += s.CombatSeconds;
            changes += s.Changes;
            blocked += s.BlockedSeconds;
        }
        float minutes = combat / 60f;
        var sb = new StringBuilder();
        sb.Append($"[SAIN stats] {when}: {Bots.Count} bots, combat {minutes:0.0} bot-min, solo changes {changes} ");
        sb.Append($"({(minutes > 0 ? changes / minutes : 0):0.0}/min), {_shortSpells} left within 1 s ({_shortGrenade} AvoidGrenade), held {_holds} ticks; ");
        sb.Append($"reloads {_reloadStarts} started ({_reloadSain} by SAIN), {_reloadGained} gained bullets, {_reloadNoGain} gained none, ");
        sb.Append($"{_reloadCancelled} cancelled, {_reloadShort} under 0.5 s, {_reloadLong} over 6 s, ");
        sb.Append($"avg {(_reloadGained + _reloadNoGain > 0 ? _reloadSeconds / (_reloadGained + _reloadNoGain) : 0):0.0} s; ");
        sb.Append($"friend in line of fire {blocked:0} s while shooting; sidesteps {_sidesteps} (+{_sidestepFails} found no spot)");
        sb.Append("; top changes: ");
        sb.Append(string.Join(", ", Pairs.OrderByDescending(p => p.Value).Take(10).Select(p => $"{p.Key.Item1}>{p.Key.Item2} {p.Value}")));
        var worst = Bots.Values.Where(b => b.CombatSeconds > 30f).OrderByDescending(b => b.Changes / b.CombatSeconds).Take(3);
        sb.Append("; most churn: ");
        sb.Append(string.Join(", ", worst.Select(b => $"{b.Name} {b.Changes / (b.CombatSeconds / 60f):0.0}/min")));
        SAINPlugin.Log.LogInfo(sb.ToString());
    }
}
#endif
