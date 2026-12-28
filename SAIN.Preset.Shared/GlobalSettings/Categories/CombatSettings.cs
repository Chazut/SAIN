#if SPT5
using System.Collections.Generic;
using System.Runtime.Serialization;
using SAIN.Preset.Shared.Attributes;

namespace SAIN.Preset.Shared.GlobalSettings.Categories;

[DataContract]
public class CombatSettings : SAINSettingsBase<CombatSettings>, ISAINSettings
{
    private const string Timing = " Turn off to use the game's or spawner's rules. Changes apply next raid.";

    [DataMember]
    [Category("Hostility")]
    [Name("Hostile PMC Groups")]
    [Description("Separate PMC groups are enemies, even in the same faction. Squadmates stay friendly." + Timing)]
    public bool PmcRivalry = true;

    [DataMember]
    [Category("Hostility")]
    [Name("PMC and Scav Hostility")]
    [Description("PMC bots and regular Scavs, including grouped and sniper Scavs, are enemies of each other." + Timing)]
    public bool PmcScavHostility = true;

    [DataMember]
    [Category("Hostility")]
    [Name("PMC and Cultist Hostility")]
    [Description("PMC bots and ordinary Cultist priests and warriors are enemies of each other. Named and event Cultists keep their own rules." + Timing)]
    public bool PmcCultistHostility = true;

    [DataMember]
    [Category("Hostility")]
    [Name("Black Division Hostility")]
    [Description("Black Division and both PMC and Scav bots are enemies of each other outside scripted locations. Includes seasonal Black Division." + Timing)]
    public bool BlackDivisionHostility = true;

    [DataMember]
    [Category("Hostility")]
    [Name("Labs Scourge Hostility")]
    [Description("On standard Labs, Scourge and his guards are enemies of Raiders and the Labs Black Division in both directions." + Timing)]
    public bool LabsHostility = true;

    public override void Init(List<ISAINSettings> list) => list.Add(this);
}
#endif
