using System;
using SAIN.Preset.Shared;
using SAIN.Preset.Shared.Models;
#if SPT5
using System.Text.Json;
using System.Text.Json.Nodes;
using SPTushonka.Common.Http;
#else
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SPT.Common.Http;
#endif

namespace SAIN;

public partial class SAINPlugin
{
    private string _startupStep;
    private bool _startupReported;

    internal TacticalStartupReport AcknowledgedStartup { get; private set; }

    private async void ReportStartup(string provider, string error)
    {
        if (_startupReported)
        {
            return;
        }

        _startupReported = true;
        try
        {
            var report = new TacticalStartupReport
            {
                Schema = 1,
                Launch = Guid.NewGuid(),
                Module = typeof(SAINPlugin).Module.ModuleVersionId,
                Version = SAINCompileConstants.SAIN_FULL_VERSION,
                Provider = provider,
                Step = _startupStep,
                Error = error,
            };
#if SPT5
            string response = await RequestHandler.PostJsonAsync("/sain/diagnostics/startup", JsonSerializer.Serialize(report));
            var receipt = JsonNode.Parse(response);
            if (receipt?["ok"]?.GetValue<bool>() != true || receipt?["launch"]?.GetValue<string>() != report.Launch.ToString("N"))
#else
            string response = await RequestHandler.PostJsonAsync("/sain/diagnostics/startup", JsonConvert.SerializeObject(report));
            var receipt = JObject.Parse(response);
            if (receipt.Value<bool?>("ok") != true || receipt.Value<string>("launch") != report.Launch.ToString("N"))
#endif
            {
                Logger.LogWarning("[SAIN] Server declined the client startup report.");
            }
            else
            {
                AcknowledgedStartup = report;
                Logger.LogInfo(
                    $"[SAIN] Server received startup report {report.Launch:N} for module {report.Module} ({provider}, {report.Step})."
                );
            }
        }
        catch (Exception ex)
        {
            Logger.LogWarning($"[SAIN] Startup report could not reach the server settings page: {ex.Message}");
        }
    }
}
