using System;
using System.Collections.Generic;
using EFT;
using SAIN.Components;
using SAIN.Preset;
#if SPT5
using BepInEx.Unity.IL2CPP;
#else
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx.Bootstrap;
#endif

namespace SAIN.SAINComponent.Classes.Decision;

internal static class CombatEscortIdentities
{
#if SPT5
    // SPT 5 assigns native roles to RUAF and Black Division. Cache the role,
    // not the IL2CPP player wrapper, which can change during a raid.
    private static readonly Dictionary<WildSpawnType, EnemyIdentity> _identifications = new();
    private static GameWorldComponent _world;
    private static object _provider;
    private static IDictionary<WildSpawnType, List<string>> _factions;

    // BepInEx IL2CPP plugins are not MonoBehaviours. If MoreBotsAPI exposes
    // its manager as a property or field, use that existing in-raid registry.
    private static IDictionary<WildSpawnType, List<string>> ReadFactions(object provider)
    {
        if (provider == null) return null;
        try
        {
            var pluginType = provider.GetType();
            var managerType = pluginType.Assembly.GetType("MoreBotsAPI.Components.FactionManager");
            var index = managerType?.GetField("WildSpawnTypeFactionDict");
            if (index == null) return null;
            object manager = null;
            foreach (var property in pluginType.GetProperties())
            {
                if (property.PropertyType != managerType || !property.CanRead || property.GetIndexParameters().Length != 0) continue;
                manager = property.GetValue(provider);
                break;
            }
            if (manager == null)
            {
                foreach (var field in pluginType.GetFields())
                {
                    if (field.FieldType != managerType) continue;
                    manager = field.GetValue(provider);
                    break;
                }
            }
            return manager == null ? null : index.GetValue(manager) as IDictionary<WildSpawnType, List<string>>;
        }
        catch (Exception ex)
        {
            Logger.LogWarning("SAIN could not read MoreBotsAPI's optional faction registry: " + ex.Message);
#else
    private sealed class Identification
    {
        internal readonly EnemyIdentity Identity;

        internal Identification(Player player)
        {
            var settings = player.Profile?.Info?.Settings;
            if (settings == null)
            {
                return;
            }

            var role = settings.Role;
            BotTypeDefinitions.BotTypes.TryGetValue(role, out var definition);
            Identity = EnemyIdentity.Identify(role.ToString(), definition?.Section, FactionsFor(role));
        }
    }

    private static ConditionalWeakTable<Player, Identification> _identifications = new();
    private static FieldInfo _factionIndex;
    private static Type _managerType;
    private static BepInEx.BaseUnityPlugin _provider;
    private static GameWorldComponent _world;

    // MoreBotsAPI attaches the manager to its plugin. Read its already-loaded raid index,
    // never its server endpoint or another bot's live group. No hard dependency for solo installs.
    private static IReadOnlyList<string> FactionsFor(WildSpawnType role)
    {
        if (_factionIndex == null || _managerType == null || _provider == null)
        {
#endif
            return null;
        }
#if !SPT5

        var manager = _provider.GetComponent(_managerType);
        return
            manager != null
            && _factionIndex.GetValue(manager) is IDictionary<WildSpawnType, List<string>> byRole
            && byRole.TryGetValue(role, out var factions)
            ? factions
            : null;
#endif
    }

    internal static void ClearWorld(GameWorldComponent ended)
    {
#if SPT5
        if (!GameIdentity.Same(_world, ended)) return;
        _identifications.Clear();
        _world = null;
        _provider = null;
        _factions = null;
#else
        if (!ReferenceEquals(_world, ended))
        {
            return;
        }

        Bind(null, null);
#endif
    }

#if !SPT5
    private static void Bind(GameWorldComponent current, BepInEx.BaseUnityPlugin plugin)
    {
        _world = current;
        _provider = plugin;
        _identifications = new ConditionalWeakTable<Player, Identification>();
        _managerType = plugin?.GetType().Assembly.GetType("MoreBotsAPI.Components.FactionManager");
        _factionIndex = _managerType?.GetField("WildSpawnTypeFactionDict");
    }
#endif

    internal static EnemyIdentity IdentityOf(Player player)
    {
#if SPT5
        IL2CPPChainloader.Instance.Plugins.TryGetValue("com.morebotsapi.tacticaltoaster", out var info);
        var provider = info?.Instance;
        if (!GameIdentity.Same(_world, GameWorldComponent.Instance) || !ReferenceEquals(_provider, provider))
        {
            _identifications.Clear();
            _world = GameWorldComponent.Instance;
            _provider = provider;
            _factions = ReadFactions(provider);
        }

        var settings = player?.Profile?.Info?.Settings;
        if (settings == null) return default;
        var role = settings.Role;
        if (_identifications.TryGetValue(role, out var identity)) return identity;
        BotTypeDefinitions.BotTypes.TryGetValue(role, out var definition);
        List<string> memberships = null;
        _factions?.TryGetValue(role, out memberships);
        identity = EnemyIdentity.Identify(role.ToString(), definition?.Section, memberships);
        _identifications.Add(role, identity);
        return identity;
#else
        Chainloader.PluginInfos.TryGetValue("com.morebotsapi.tacticaltoaster", out var info);
        var instance = info?.Instance;
        if (!ReferenceEquals(_world, GameWorldComponent.Instance) || !ReferenceEquals(instance, _provider))
        {
            Bind(GameWorldComponent.Instance, instance);
        }

        return _identifications.GetValue(player, p => new Identification(p)).Identity;
#endif
    }
}
