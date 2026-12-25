using System.Reflection;
using SAIN.Preset.Shared;

[assembly: AssemblyTitle(SAIN.AssemblyInfoClass.Description)]
[assembly: AssemblyDescription(SAIN.AssemblyInfoClass.Description)]
[assembly: AssemblyCopyright(SAIN.AssemblyInfoClass.Copyright)]
[assembly: AssemblyFileVersion(SAINVersionInfo.SAINVersion)]

namespace SAIN;

public static class AssemblyInfoClass
{
    public const string Title = SAINName;
    public const string Description = "Full Revamp of Escape from Tarkov's AI System.";
    public const string Configuration = SPTVersion;
    public const string Company = "";
    public const string Product = SAINName;
    public const string Copyright = "Copyright © 2026 Solarint";
    public const string Trademark = "";
    public const string Culture = "";

#if SPT5
    public const int TarkovVersion = 48982; // SPT 5.0 BE: EFT 1.3.5.1.48982
#else
    public const int TarkovVersion = 40743;
#endif

    public const string EscapeFromTarkov = "EscapeFromTarkov.exe";

    public const string SAINGUID = "me.sol.sain";
    public const string SAINName = "SAIN";

    public const string SPTVersion = SAINVersionInfo.SptVersion;

    public const string RealismModKey = "RealismMod";

#if SPT5
    public const string SPTGUID = "com.sptushonka.core";
#else
    public const string SPTGUID = "com.SPT.core";
#endif
    public const string QuestingBotsGUID = "com.DanW.QuestingBots";
    public const string FikaGUID = "com.fika.core";
    public const string FikaHeadlessGUID = "com.fika.headless";
    public const string LootingBotsGUID = "me.skwizzy.lootingbots";

    public const string BigBrainGUID = "xyz.drakia.bigbrain";
#if SPT5
    public const string BigBrainVersion = ">=2.0.0"; // BepInEx 6 reads this as a semver range: "1.5.0" meant exactly 1.5.0
#else
    public const string BigBrainVersion = "1.5.0";
#endif
}
