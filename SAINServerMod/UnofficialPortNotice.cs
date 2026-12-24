using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;

namespace SAINServerMod;

// Unofficial-port notice in the server console and log, on every start, so support channels can see it in shared logs.
// Runs late in startup so it sits near the end of the console output.
[Injectable(TypePriority = OnLoadOrder.PostLoad + 100000)]
public sealed class UnofficialPortNotice(ISptLogger<UnofficialPortNotice> logger) : IOnLoad
{
    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        logger.Warning("==================================================================");
        logger.Warning("UNOFFICIAL VERSION OF SAIN DETECTED: FUMS PORT FOR SPT 5.0.");
        logger.Warning("DO NOT PROVIDE SUPPORT FOR THIS MOD, AND DO NOT REPORT ITS ISSUES TO THE ORIGINAL AUTHOR.");
        logger.Warning("It is a proof of concept, not an official release, and may not work as intended.");
        logger.Warning("==================================================================");
        return Task.CompletedTask;
    }
}
