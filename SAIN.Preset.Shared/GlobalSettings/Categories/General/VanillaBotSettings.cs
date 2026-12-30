using System.Runtime.Serialization;
using SAIN.Preset.Shared.Attributes;

namespace SAIN.Preset.Shared.GlobalSettings.Categories.General;

[DataContract]
public class VanillaBotSettings : SAINSettingsBase<VanillaBotSettings>, ISAINSettings
{
    [DataMember]
    [Name("Vanilla Scavs")]
    [Description(
        "REQUIRES RESTART OF GAME. Non Player-Scavs will have vanilla ai behavior. Disabling sain for player scavs is not currently possible."
    )]
    public bool VanillaScavs = false;

    [DataMember]
    [Name("Vanilla Bosses")]
    [Description("REQUIRES RESTART OF GAME. Bosses (other than those with separate config options) will have vanilla ai behavior.")]
    public bool VanillaBosses = false;

    [DataMember]
    [Name("Vanilla Boss Followers")]
    [Description("REQUIRES RESTART OF GAME. Boss Followers (other than those with separate config options) will have vanilla ai behavior.")]
    public bool VanillaFollowers = false;

    [DataMember]
    [Name("Vanilla Goons")]
    [Description(
        "REQUIRES RESTART OF GAME. Goons will have vanilla behavior. This disables custom personality edits specially made for the goons and I will be very sad."
    )]
    public bool VanillaGoons = false;

    [DataMember]
    [Name("Vanilla Bloodhounds")]
    [Description("REQUIRES RESTART OF GAME")]
    public bool VanillaBloodHounds = false;

    [DataMember]
    [Name("Vanilla Rogues")]
    [Description("REQUIRES RESTART OF GAME")]
    public bool VanillaRogues = false;

    [DataMember]
    [Name("Vanilla Raiders")]
    [Description("REQUIRES RESTART OF GAME")]
    public bool VanillaRaiders = false;

    [DataMember]
#if SPT5
    [Name("Vanilla Sentries")]
    [Description("REQUIRES RESTART OF GAME. The posted guards (role sentry) added in Tarkov 1.3, found on Shoreline.")]
    public bool VanillaSentries = false;

    [DataMember]
    [Name("Vanilla Black Division")]
    [Description(
        "REQUIRES RESTART OF GAME. Black Division operators, raiders, squad leaders and their guards (added in Tarkov 1.3) will have vanilla behavior."
    )]
    public bool VanillaBlackDivision = false;

    [DataMember]
    [Name("Vanilla RUAF")]
    [Description("REQUIRES RESTART OF GAME. Russian Armed Forces soldiers and snipers (added in Tarkov 1.3) will have vanilla behavior.")]
    public bool VanillaRUAF = false;

    [DataMember]
    [Name("Vanilla Wedge")]
    [Description("REQUIRES RESTART OF GAME. Wedge, his Labs guards and the Scourge (added in Tarkov 1.3) will have vanilla behavior.")]
    public bool VanillaWedge = false;

    [DataMember]
#endif
    [Name("Vanilla Cultists")]
    [Description("REQUIRES RESTART OF GAME")]
    public bool VanillaCultists = false;

    [DataMember]
    [Name("Vanilla Labyrinth Bots")]
    [Description(
        "REQUIRES RESTART OF GAME. Shadow of Tagilla, Vengeful Killa, and their followers on Labyrinth will have vanilla behavior."
    )]
    public bool VanillaLabyrinthBots = false;

    [DataMember]
    [Name("Vanilla Special Bots")]
    [Description("REQUIRES RESTART OF GAME. Obdolbs (crazy) Scavs and Santa will have vanilla behavior.")]
    public bool VanillaSpecialBots = false;

    [DataMember]
    [Name("Headshot Protection from Vanilla Bots")]
    [Description(
        "The game cancels some hits on you from certain bots: headshots, and shots right after they sprint. "
            + "On: bots SAIN doesn't control, like sniper Scavs, keep that rule. Off: every hit counts. Hits from SAIN bots always count."
    )]
    public bool VanillaBotsKeepMissRule = true;
}
