using System;
using System.Reflection;
using SAIN.Helpers;
using UnityEngine;
using static SAIN.AssemblyInfoClass;
#if SPT5
using BepInEx.Unity.IL2CPP;
#else
using BepInEx.Bootstrap;
using static SAIN.Editor.SAINLayout;
#endif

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
#if SPT5
        private static Func<bool> _isServer;
        private static Func<bool> _isClient;
#else
        private static Assembly FikaAssembly { get; set; }
        private static Type FikaBackendUtils { get; set; }
        private static PropertyInfo IsServerProperty { get; set; }
        private static PropertyInfo IsClientProperty { get; set; }
#endif

        public static void InitializeInterop()
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
#if SPT5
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
#else
                if (assembly.GetName().Name == "Fika.Core")
                {
                    FikaAssembly = assembly;
                    break;
                }
            }

            if (FikaAssembly == null)
            {
                return;
            }

            FikaBackendUtils = FikaAssembly.GetType("Fika.Core.Main.Utils.FikaBackendUtils");
            IsServerProperty = FikaBackendUtils.GetProperty("IsServer", BindingFlags.Public | BindingFlags.Static);
            IsClientProperty = FikaBackendUtils.GetProperty("IsClient", BindingFlags.Public | BindingFlags.Static);
        }

        public static bool IsServer()
        {
            if (IsServerProperty == null)
            {
                return false;
            }

            return (bool)IsServerProperty.GetValue(null);
        }

        public static bool IsClient()
        {
            if (IsClientProperty == null)
            {
                return false;
            }

            return (bool)IsClientProperty.GetValue(null);
        }
#endif
    }

    public static void CheckPlugins()
    {
#if SPT5
        if (IL2CPPChainloader.Instance.Plugins.ContainsKey(FikaGUID))
#else
        if (Chainloader.PluginInfos.ContainsKey(FikaGUID))
#endif
        {
            ProjectFikaLoaded = true;

            FikaInterop.InitializeInterop();

            Logger.LogInfo($"SAIN: Project Fika Detected.");
        }

#if SPT5
        if (IL2CPPChainloader.Instance.Plugins.ContainsKey(FikaHeadlessGUID))
#else
        if (Chainloader.PluginInfos.ContainsKey(FikaHeadlessGUID))
#endif
        {
            ProjectFikaHeadlessLoaded = true;
            Logger.LogInfo($"SAIN: Project Fika Headless Detected.");
        }

#if SPT5
        if (IL2CPPChainloader.Instance.Plugins.ContainsKey(QuestingBotsGUID))
#else
        if (Chainloader.PluginInfos.ContainsKey(QuestingBotsGUID))
#endif
        {
            QuestingBotsLoaded = true;
            Logger.LogInfo($"SAIN: Questing Bots Detected.");
        }
#if SPT5
        if (IL2CPPChainloader.Instance.Plugins.ContainsKey(LootingBotsGUID))
#else

        if (Chainloader.PluginInfos.ContainsKey(LootingBotsGUID))
#endif
        {
            LootingBotsLoaded = true;
            Logger.LogInfo($"SAIN: Looting Bots Detected.");
        }
#if SPT5
        if (IL2CPPChainloader.Instance.Plugins.ContainsKey(RealismModKey))
#else

        if (Chainloader.PluginInfos.ContainsKey(RealismModKey))
#endif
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

#if !SPT5
    public static void ModDetectionGUI()
    {
        BeginVertical();

        BeginHorizontal();
        IsDetected(LootingBotsLoaded, "Looting Bots");
        IsDetected(QuestingBotsLoaded, "Questing Bots");
        IsDetected(RealismLoaded, "Realism Mod");
        EndHorizontal();

        EndVertical();
    }

    private static void IsDetected(bool value, string name)
    {
        Label(name);
        Box(value ? "Detected" : "Not Detected");
    }

#endif
    private static readonly float ModsCheckTimer = -1f;
    private static bool ModsChecked = false;
}
