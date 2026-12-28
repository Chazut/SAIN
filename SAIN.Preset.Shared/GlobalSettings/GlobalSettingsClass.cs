using System.Runtime.Serialization;
using SAIN.Preset.Shared.Attributes;
using SAIN.Preset.Shared.GlobalSettings.Categories;
using SAIN.Preset.Shared.GlobalSettings.Categories.General;
using SAIN.Preset.Shared.GlobalSettings.Categories.Look;
using SAIN.Preset.Shared.Personalities;

namespace SAIN.Preset.Shared.GlobalSettings;

[DataContract]
public class GlobalSettingsClass : SettingsGroupBase<GlobalSettingsClass>
{
    // SPT 5.0 port fix: every construction (each deserialized preset bundle) used to
    // overwrite Instance. Now the loaded preset claims it by assigning Instance;
    // until then, the last constructed object stands in, as before.
    [Hidden]
    [IgnoreDataMember]
#if SPT5
    public static GlobalSettingsClass Instance
    {
        get { return _owner ?? _lastConstructed; }
        set { _owner = value; }
    }

    private static GlobalSettingsClass _owner;
    private static GlobalSettingsClass _lastConstructed;
#else
    public static GlobalSettingsClass Instance;
#endif

    [IgnoreDataMember]
    public bool CombatTacticsEnabled { get; internal set; } = true;

    public GlobalSettingsClass()
        : this(true) { }

    public static GlobalSettingsClass CreateDetached()
    {
        return new(false);
    }

    internal GlobalSettingsClass(bool makeCurrent)
    {
        if (makeCurrent)
        {
#if SPT5
            _lastConstructed = this;
#else
            Instance = this;
#endif
        }
    }

    public override void Init()
    {
        InitList();
        CreateDefaults();
        Update();
    }

    [DataMember]
    public DifficultySettings Difficulty = new();

    [DataMember]
    public GeneralSettings General = new();

#if SPT5
    [DataMember]
    public CombatSettings Combat = new();
#endif

    [DataMember]
    public AimSettings Aiming = new();

    [DataMember]
    public HearingSettings Hearing = new();

    [DataMember]
    public SAINLocationSettingsClass Location = new();

    [DataMember]
    public LookSettings Look = new();

    [DataMember]
    public MindSettings Mind = new();

    [DataMember]
    public MoveSettings Move = new();

    [DataMember]
    public SteeringSettings Steering = new();

    [DataMember]
    public ShootSettings Shoot = new();

    [DataMember]
    public TalkSettings Talk = new();

    [DataMember]
    [Name("Squad Talk")]
    public SquadTalkSettings SquadTalk = new();

    [DataMember]
    [Name("Power Level Calculation")]
    public PowerCalcSettings PowerCalc = new();

    public override void InitList()
    {
        SettingsList.Clear();

        Difficulty.Init(SettingsList);
        General.Init(SettingsList);
#if SPT5
        (Combat ??= new()).Init(SettingsList);
#endif
        Aiming.Init(SettingsList);
        Hearing.Init(SettingsList);
        Location.Init(SettingsList);
        Look.Init(SettingsList);
        Mind.Init(SettingsList);
        Move.Init(SettingsList);
        Shoot.Init(SettingsList);
        Talk.Init(SettingsList);
        SquadTalk.Init(SettingsList);
        PowerCalc.Init(SettingsList);
        Steering.Init(SettingsList);
    }
}
