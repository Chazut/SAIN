using System;
using System.Reflection;
using BepInEx.Unity.IL2CPP;
using SAIN.Helpers;
using UnityEngine;
using static SAIN.AssemblyInfoClass;

namespace SAIN;

public static class ModDetection
{
    static ModDetection()
    {
        ModsCheckTimer = Time.time + 5f;
    }

    public static void ManualUpdate()
    {
        if (!ModsChecked && ModsCheckTimer < Time.time && ModsCheckTimer > 0)
        {
            ModsChecked = true;
            CheckPlugins();
        }
    }

    public static bool LootingBotsLoaded { get; private set; }
    public static bool RealismLoaded { get; private set; }
    public static bool QuestingBotsLoaded { get; private set; }
    public static bool ProjectFikaLoaded { get; private set; }
    public static bool ProjectFikaHeadlessLoaded { get; private set; }

    public static class FikaInterop
    {
        private static Func<bool> _isServer;
        private static Func<bool> _isClient;

        public static void InitializeInterop()
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (assembly.GetName().Name != "Fika.Core")
                {
                    continue;
                }

                var type = assembly.GetType("Fika.Core.Main.Utils.FikaBackendUtils");
                _isServer = ReadFlag(type, "IsServer");
                _isClient = ReadFlag(type, "IsClient");
                break;
            }

            if (_isServer == null && _isClient == null)
            {
                Logger.LogWarning("SAIN could not determine Fika authority. Skipping local bot control.");
            }
        }

        // Bind once, but read the role in the current raid. Fika may switch between host and client.
        private static Func<bool> ReadFlag(Type type, string name)
        {
            var getter = type?.GetProperty(name, BindingFlags.Public | BindingFlags.Static)?.GetGetMethod();
            return getter?.ReturnType == typeof(bool) ? getter.CreateDelegate<Func<bool>>() : null;
        }

        public static bool IsServer() => _isServer?.Invoke() == true;

        public static bool IsClient() => _isClient?.Invoke() ?? (ProjectFikaLoaded && !IsServer());
    }

    public static void CheckPlugins()
    {
        if (IL2CPPChainloader.Instance.Plugins.ContainsKey(FikaGUID))
        {
            ProjectFikaLoaded = true;

            FikaInterop.InitializeInterop();

            Logger.LogInfo($"SAIN: Project Fika Detected.");
        }

        if (IL2CPPChainloader.Instance.Plugins.ContainsKey(FikaHeadlessGUID))
        {
            ProjectFikaHeadlessLoaded = true;
            Logger.LogInfo($"SAIN: Project Fika Headless Detected.");
        }

        if (IL2CPPChainloader.Instance.Plugins.ContainsKey(QuestingBotsGUID))
        {
            QuestingBotsLoaded = true;
            Logger.LogInfo($"SAIN: Questing Bots Detected.");
        }
        if (IL2CPPChainloader.Instance.Plugins.ContainsKey(LootingBotsGUID))
        {
            LootingBotsLoaded = true;
            Logger.LogInfo($"SAIN: Looting Bots Detected.");
        }
        if (IL2CPPChainloader.Instance.Plugins.ContainsKey(RealismModKey))
        {
            RealismLoaded = true;
            Logger.LogInfo($"SAIN: Realism Detected.");
        }
    }

    public static void UpdateArmorClassCoef()
    {
        if (RealismLoaded)
        {
            EFTCoreSettings.UpdateArmorClassCoef(3.5f);
            Logger.LogInfo($"Realism Detected, updating armor class number to reflect new armor classes...");
        }
        else
        {
            EFTCoreSettings.UpdateArmorClassCoef(6f);
        }
    }

    private static readonly float ModsCheckTimer = -1f;
    private static bool ModsChecked = false;
}
