using System;
using System.Collections.Generic;
using BepInEx.Unity.IL2CPP;
using EFT;
using SAIN.Components;
using SAIN.Preset;

namespace SAIN.SAINComponent.Classes.Decision;

internal static class CombatEscortIdentities
{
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
            return null;
        }
    }

    internal static void ClearWorld(GameWorldComponent ended)
    {
        if (!GameIdentity.Same(_world, ended)) return;
        _identifications.Clear();
        _world = null;
        _provider = null;
        _factions = null;
    }

    internal static EnemyIdentity IdentityOf(Player player)
    {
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
    }
}
