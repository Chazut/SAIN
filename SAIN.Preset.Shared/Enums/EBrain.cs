namespace SAIN.Preset.Shared.Enums;

public enum EBrain
{
    ArenaFighter,
    BossBully,
    BossGluhar,
    BossBoar,
    BossPartisan,
    Knight,
    BossKojaniy,
    BossSanitar,
    BossKolontay,
    Tagilla,
    TagillaAgro,
    BossTest,

    Obdolbs,
    ExUsec,
    BigPipe,
    BirdEye,
    FollowerBully,
    FollowerGluharAssault,
    FollowerGluharProtect,
    FollowerGluharScout,
    FollowerKojaniy,
    FollowerSanitar,
    FlBoar,
    FlBoarCl,
    FlBoarSt,
    FlKlnAslt,
    KolonSec,
    TagillaFollower,
    HelperAgro,

    Gifter,
    Killa,
    KillaAgro,
    Marksman,
    BoarSniper,
    PMC,
    SectantPriest,
    SctPredvst,
    PrizrakSt,
    Oni,
    SectantWarrior,
    CursAssault,
    Assault,
    PmcBear,
    PmcUsec,
    InfectedSlow,
#if SPT5

    // SPT 5.0 (game 1.3.5): free-roaming Rogues (role exUsecFree) run their own brain. Appended to keep the
    // values of the names above.
    ExUsecFree,

    // SPT 5.0 (game 1.3.5): the sentry role (Shoreline's posted guards) runs its own brain, "Sentry". Appended.
    Sentry,

    // SPT 5.0 (game 1.3.5): brains of the new roles, read in game from Brain.BaseBrain.ShortName() (Customs, forced
    // spawns, 2026-12-06). Appended to keep the values above. bossWedgeLab and followerWedgeLab share WedgeLab.
    BlackDiv, // blackDivision
    PmcBotBlackDiv, // pmcBotBlackDiv (Black Division raiders)
    BossBullyBlackDiv, // bossBullyBlackDiv (Black Division squad leader)
    FollowerBullyBlackDiv, // followerBullyBlackDiv
    VSRF, // vsRF (RUAF soldiers)
    VSRFSnipe, // vsRFSniper
    Wedge, // bossWedge
    WedgeLab, // bossWedgeLab, followerWedgeLab
#endif
}
