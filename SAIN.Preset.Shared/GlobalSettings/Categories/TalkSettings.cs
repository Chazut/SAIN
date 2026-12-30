using System.Collections.Generic;
using System.Runtime.Serialization;
using SAIN.Preset.Shared.Attributes;

namespace SAIN.Preset.Shared.GlobalSettings.Categories;

[DataContract]
public class TalkSettings : SAINSettingsBase<TalkSettings>, ISAINSettings
{
    [DataMember]
    [Category("Peaceful Talk")]
    [Name("Talkative Scavs")]
    [Description("When at peace, scavs will talk to each other and be noisy. Revealing their location.")]
    public bool TalkativeScavs = true;

    [DataMember]
    [Category("Peaceful Talk")]
    [Name("Talkative PMCs")]
    [Description("When at peace, pmcs will talk to each other and be noisy. Revealing their location.")]
    public bool TalkativePMCs = false;

    [DataMember]
    [Category("Peaceful Talk")]
    [Name("Talkative Raiders and Rogues")]
    [Description("When at peace, raiders and rogues will talk to each other and be noisy. Revealing their location.")]
    public bool TalkativeRaidersRogues = true;

    [DataMember]
    [Category("Peaceful Talk")]
    [Name("Talkative Bosses")]
    [Description("When at peace, Bosses and boss guards will talk to each other and be noisy. Revealing their location.")]
    public bool TalkativeBosses = true;

    [DataMember]
    [Category("Peaceful Talk")]
    [Name("Talkative Goons")]
    [Description("When at peace, The Goons will talk to each other and be noisy. Revealing their location.")]
    public bool TalkativeGoons = true;
#if SPT5

    // SPT 5.0 (game 1.3.5): Black Division operators and raiders. Their squad leaders and guards are bosses and
    // followers, so Talkative Bosses covers them.
    [DataMember]
    [Category("Peaceful Talk")]
    [Name("Talkative Black Division")]
    [Description("When at peace, Black Division operators and raiders will talk to each other and be noisy. Revealing their location. Their squad leaders and guards follow Talkative Bosses.")]
    public bool TalkativeBlackDivision = true;
#endif

    [DataMember]
    [Category("Spotting an Enemy")]
    [Name("Scav Shout Chance")]
    [Description("How often scavs shout when they first see an enemy. Half this chance when they find one again after losing them.")]
    [Percentage]
    public float ContactShoutChanceScavs = 70f;

    [DataMember]
    [Category("Spotting an Enemy")]
    [Name("Raider, Rogue, Boss and Guard Shout Chance")]
    [Description("The same for everybody who isn't a scav or a PMC: raiders, rogues, bosses, guards, the Goons, Black Division. Cultists stay quiet.")]
    [Percentage]
    public float ContactShoutChanceOthers = 45f;

    [DataMember]
    [Category("Spotting an Enemy")]
    [Name("PMC Shout Chance")]
    [Description("The same for PMCs and player scavs. Low, because real players rarely shout.")]
    [Percentage]
    public float ContactShoutChancePMCs = 5f;

    [DataMember]
    [Name("Human Response Chance")]
    [Description("Percentage chance to respond to a voiceline from a friendly human player.")]
    [Category("Friendly Response")]
    [Percentage]
    public float FriendlyReponseChance = 85f;

    [DataMember]
    [Name("AI Response Chance")]
    [Description("Percentage chance to respond to a voiceline from a friendly AI player.")]
    [Category("Friendly Response")]
    [Percentage]
    public float FriendlyReponseChanceAI = 80f;

    [DataMember]
    [Name("Human Response Max Distance")]
    [Category("Friendly Response")]
    [Percentage]
    public float FriendlyReponseDistance = 65f;

    [DataMember]
    [Name("AI Response Max Distance")]
    [Category("Friendly Response")]
    [Percentage]
    public float FriendlyReponseDistanceAI = 35f;

    [DataMember]
    [Name("Response Frequency")]
    [Description("2 = 1 check every 2 second")]
    [Category("Friendly Response")]
    [MinMax(0.5f, 10f)]
    public float FriendlyResponseFrequencyLimit = 1f;

    [DataMember]
    [Name("Response Delay Randomization Min")]
    [Category("Friendly Response")]
    [MinMax(0.25f, 3f)]
    public float FriendlyResponseMinRandomDelay = 0.33f;

    [DataMember]
    [Name("Response Delay Randomization Max")]
    [Category("Friendly Response")]
    [MinMax(0.25f, 3f)]
    public float FriendlyResponseMaxRandomDelay = 0.75f;

    // Keep the original preset key so existing mute preferences survive the update.
    [DataMember]
    [Name("Mute PMC and player scav voices")]
    [Description(
        "Silences AI PMCs and AI player scavs, including squad calls, taunts, breathing and hurt sounds. Death cries, including fake ones, can still play."
    )]
    public bool MuteBotPainVoices = false;

    [DataMember]
    [Name("Vanilla Bot Talking")]
    [Description("Use the game's own bot chatter. The separate voice mute setting for PMCs and player scavs still applies.")]
    public bool DisableBotTalkPatching = false;

    public override void Init(List<ISAINSettings> list)
    {
        list.Add(this);
    }
}
