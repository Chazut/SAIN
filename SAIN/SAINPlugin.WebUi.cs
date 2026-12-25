using System;
using BepInEx.Configuration;
using UnityEngine;
#if SPT5
using BepInEx.Unity.IL2CPP;
using BepInEx.Unity.IL2CPP.Configuration;
using SPTushonka.Common.Http;
#else
using BepInEx.Bootstrap;
using SPT.Common.Http;
#endif

namespace SAIN;

public partial class SAINPlugin
{
    private ConfigEntry<KeyboardShortcut> _webUiShortcut;

    private void BindWebUiShortcut()
    {
#if SPT5
        if (Application.isBatchMode || IL2CPPChainloader.Instance.Plugins.ContainsKey(AssemblyInfoClass.FikaHeadlessGUID))
#else
        if (Application.isBatchMode || Chainloader.PluginInfos.ContainsKey(AssemblyInfoClass.FikaHeadlessGUID))
#endif
        {
            return;
        }

        // Keep the original config key so players retain their custom binding.
        _webUiShortcut = Config.Bind(
            "SAIN Editor",
            "Open Editor Shortcut",
            new KeyboardShortcut(KeyCode.F6),
            "Open the current server's SAIN presets page in your default browser."
        );
    }

    private void UpdateWebUiShortcut()
    {
#if SPT5
        if (_webUiShortcut == null || !Helpers.WinKeys.Pressed(_webUiShortcut.Value) || !Application.isFocused)
#else
        if (_webUiShortcut == null || !_webUiShortcut.Value.IsDown() || !Application.isFocused)
#endif
        {
            return;
        }

        try
        {
            if (
                !Uri.TryCreate(RequestHandler.Host, UriKind.Absolute, out var server)
                || (server.Scheme != Uri.UriSchemeHttp && server.Scheme != Uri.UriSchemeHttps)
                || server.UserInfo.Length != 0
            )
            {
                Logger.LogWarning("Cannot open the SAIN WebUI because the server address is unavailable.");
                return;
            }

            Application.OpenURL(server.GetLeftPart(UriPartial.Path).TrimEnd('/') + "/sain/presets");
        }
        catch (Exception ex)
        {
            Logger.LogWarning($"Could not open the SAIN WebUI: {ex.Message}");
        }
    }
}
