#if SPT5
using Comfort.Common;
using EFT;

namespace SAIN.Patches.Fixes;

internal static class WeaponCallbackGuard
{
    // A missing reference alone does not establish that the game has disposed a bot.
    internal static bool SelectorDisposedAtShutdown(BotWeaponManager manager)
    {
        return manager is { _disposed: true, Selector: null }
            && Singleton<AbstractGame>.Instance?.Status is GameStatus.SoftStopping or GameStatus.Stopping or GameStatus.Stopped;
    }
}
#endif
