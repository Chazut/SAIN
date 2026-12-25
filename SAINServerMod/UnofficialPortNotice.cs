#if SPT5
using SAIN.Preset.Shared;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;

namespace SAINServerMod;

[Injectable(TypePriority = OnLoadOrder.PostLoad + 100000)]
public sealed class UnofficialPortNotice(ISptLogger<UnofficialPortNotice> logger) : IOnLoad
{
    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        logger.Info($"[SAIN] SPT 5.0 test build {SAINVersionInfo.SAINFullVersion} based on Fums' port, with Combat Tactics integrated.");
        return Task.CompletedTask;
    }
}
#endif
