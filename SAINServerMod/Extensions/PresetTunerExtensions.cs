using SAIN.Preset.Shared.BotSettings.SAINSettings;
using SAIN.Preset.Shared.Enums;
using SAIN.Preset.Shared.GlobalSettings;
using SAIN.Preset.Shared.GlobalSettings.Categories;
using SAIN.Preset.Shared.Helpers;

namespace SAINServerMod.Extensions;

public static class PresetTunerExtensions
{
    public static void ApplyTuning(
        this SAINDifficulty difficulty,
        GlobalSettingsClass global,
        Dictionary<ESainWildSpawnType, SAINSettingsGroupClass> botSettings
    )
    {
        switch (difficulty)
        {
            case SAINDifficulty.easy:
                global.ApplyEasy(botSettings);
                break;
            case SAINDifficulty.lesshard:
                global.ApplyNormal(botSettings);
                break;
            case SAINDifficulty.hard:
                global.ApplyBase(botSettings);
                break;
            case SAINDifficulty.harderpmcs:
                global.ApplyBase(botSettings);
                botSettings.ApplyHarderPMCs();
                break;
            case SAINDifficulty.veryhard:
                global.ApplyVeryHard(botSettings);
                break;
            case SAINDifficulty.deathwish:
                global.ApplyImpossible(botSettings);
                break;
        }

        botSettings.ApplyEasySameAsNormal();
    }

    // Everything the tuning above sets per difficulty. Values copied from the game stay as they are.
    private static void ApplyEasySameAsNormal(this Dictionary<ESainWildSpawnType, SAINSettingsGroupClass> botSettings)
    {
        foreach (var botsetting in botSettings)
        {
            if (!botsetting.Key.IsEasySameAsNormal())
            {
                continue;
            }

            var easy = botsetting.Value.Settings[ESainBotDifficulty.easy];
            var normal = botsetting.Value.Settings[ESainBotDifficulty.normal];
            easy.Move.STRAFE_SPEED = normal.Move.STRAFE_SPEED;
            easy.Core.VisibleAngle = normal.Core.VisibleAngle;
            easy.Core.VisibleDistance = normal.Core.VisibleDistance;
            easy.Aiming.FasterCQBReactions = normal.Aiming.FasterCQBReactions;
            easy.Aiming.AimForHeadChance = normal.Aiming.AimForHeadChance;
        }
    }

    private static void ApplyEasy(this GlobalSettingsClass global, Dictionary<ESainWildSpawnType, SAINSettingsGroupClass> botSettings)
    {
        ApplyBase(global, botSettings);

        global.Shoot.BOT_RECOIL_COEF = 4.3f;
        global.Move.LONG_RANGE_SIDESTEP_PAUSE = 4f;
        global.Difficulty.ScatteringCoef = 2.7f;
        global.Difficulty.PRECISION_SPEED_COEF = 0.33f;
        global.Difficulty.ACCURACY_SPEED_COEF = 2f;
        global.Difficulty.HearingDistanceCoef = 0.45f;
        global.Aiming.FasterCQBReactionsGlobal = false;
        global.Difficulty.VisibleDistCoef = 0.5f;
        global.Difficulty.GainSightCoef = 0.33f;

        foreach (var bot in botSettings)
        {
            bot.Value.DifficultyModifier = MathExt.Round100(MathExt.Clamp(bot.Value.DifficultyModifier * 0.5f, 0.01f, 2f));
            foreach (var setting in bot.Value.Settings)
            {
                setting.Value.Core.VisibleAngle = 120f;
                setting.Value.Shoot.FireratMulti *= 0.4f;
                setting.Value.Shoot.BurstMulti *= 0.5f;
                if (setting.Value.Aiming.MAX_AIM_TIME < 2f)
                {
                    setting.Value.Aiming.MAX_AIM_TIME = 2f;
                }

                if (setting.Value.Aiming.MAX_AIMING_UPGRADE_BY_TIME < 0.4f)
                {
                    setting.Value.Aiming.MAX_AIMING_UPGRADE_BY_TIME = 0.4f;
                }
            }
        }

        foreach (var botsetting in botSettings)
        {
            if (botsetting.Key.IsBossOrFollower())
            {
                var settings = botsetting.Value.Settings;

                var easy = settings[ESainBotDifficulty.easy];
                easy.Move.STRAFE_SPEED = 0.4f;

                var normal = settings[ESainBotDifficulty.normal];
                normal.Move.STRAFE_SPEED = 0.5f;

                var hard = settings[ESainBotDifficulty.hard];
                hard.Move.STRAFE_SPEED = 0.55f;

                var impossible = settings[ESainBotDifficulty.impossible];
                impossible.Move.STRAFE_SPEED = 0.65f;
            }

            if (MovesLikePmc(botsetting.Key))
            {
                var pmcSettings = botsetting.Value.Settings;

                var easy = pmcSettings[ESainBotDifficulty.easy];
                easy.Move.STRAFE_SPEED = 0.4f;

                var normal = pmcSettings[ESainBotDifficulty.normal];
                normal.Move.STRAFE_SPEED = 0.5f;

                var hard = pmcSettings[ESainBotDifficulty.hard];
                hard.Move.STRAFE_SPEED = 0.55f;

                var impossible = pmcSettings[ESainBotDifficulty.impossible];
                impossible.Move.STRAFE_SPEED = 0.75f;
            }

            if (botsetting.Key == ESainWildSpawnType.assault || botsetting.Key == ESainWildSpawnType.assaultGroup)
            {
                var settings = botsetting.Value.Settings;

                var easy = settings[ESainBotDifficulty.easy];
                easy.Move.STRAFE_SPEED = 0.35f;

                var normal = settings[ESainBotDifficulty.normal];
                normal.Move.STRAFE_SPEED = 0.45f;

                var hard = settings[ESainBotDifficulty.hard];
                hard.Move.STRAFE_SPEED = 0.45f;

                var impossible = settings[ESainBotDifficulty.impossible];
                impossible.Move.STRAFE_SPEED = 0.5f;
            }
        }
    }

    private static void ApplyNormal(this GlobalSettingsClass global, Dictionary<ESainWildSpawnType, SAINSettingsGroupClass> botSettings)
    {
        ApplyBase(global, botSettings);

        global.Shoot.BOT_RECOIL_COEF = 3.4f;
        global.Move.LONG_RANGE_SIDESTEP_PAUSE = 3f;
        global.Difficulty.ScatteringCoef = 1.7f;
        global.Difficulty.PRECISION_SPEED_COEF = 0.7f;
        global.Difficulty.ACCURACY_SPEED_COEF = 1.2f;
        global.Difficulty.VisibleDistCoef = 0.75f;
        global.Difficulty.GainSightCoef = 0.75f;
        global.Difficulty.HearingDistanceCoef = 0.7f;
        global.Aiming.FasterCQBReactionsGlobal = false;

        foreach (var bot in botSettings)
        {
            bot.Value.DifficultyModifier = MathExt.Round100(MathExt.Clamp(bot.Value.DifficultyModifier * 0.85f, 0.01f, 2f));
            foreach (var setting in bot.Value.Settings)
            {
                setting.Value.Core.VisibleAngle = Math.Min(setting.Value.Core.VisibleAngle, 150f);
                setting.Value.Shoot.FireratMulti *= 0.8f;
            }
        }

        foreach (var botsetting in botSettings)
        {
            if (botsetting.Key.IsBossOrFollower())
            {
                var settings = botsetting.Value.Settings;

                var easy = settings[ESainBotDifficulty.easy];
                easy.Move.STRAFE_SPEED = 0.5f;

                var normal = settings[ESainBotDifficulty.normal];
                normal.Move.STRAFE_SPEED = 0.65f;

                var hard = settings[ESainBotDifficulty.hard];
                hard.Move.STRAFE_SPEED = 0.8f;

                var impossible = settings[ESainBotDifficulty.impossible];
                impossible.Move.STRAFE_SPEED = 1.0f;
            }

            if (MovesLikePmc(botsetting.Key))
            {
                var pmcSettings = botsetting.Value.Settings;

                var easy = pmcSettings[ESainBotDifficulty.easy];
                easy.Move.STRAFE_SPEED = 0.4f;

                var normal = pmcSettings[ESainBotDifficulty.normal];
                normal.Move.STRAFE_SPEED = 0.6f;

                var hard = pmcSettings[ESainBotDifficulty.hard];
                hard.Move.STRAFE_SPEED = 0.7f;

                var impossible = pmcSettings[ESainBotDifficulty.impossible];
                impossible.Move.STRAFE_SPEED = 0.9f;
            }

            if (botsetting.Key == ESainWildSpawnType.assault || botsetting.Key == ESainWildSpawnType.assaultGroup)
            {
                var settings = botsetting.Value.Settings;

                var easy = settings[ESainBotDifficulty.easy];
                easy.Move.STRAFE_SPEED = 0.4f;

                var normal = settings[ESainBotDifficulty.normal];
                normal.Move.STRAFE_SPEED = 0.45f;

                var hard = settings[ESainBotDifficulty.hard];
                hard.Move.STRAFE_SPEED = 0.5f;

                var impossible = settings[ESainBotDifficulty.impossible];
                impossible.Move.STRAFE_SPEED = 0.65f;

                easy.Move.LEAN_TOGGLE = false;
                normal.Move.LEAN_TOGGLE = false;
                hard.Move.LEAN_TOGGLE = false;
                impossible.Move.LEAN_TOGGLE = false;
            }
        }
    }

    private static readonly ESainWildSpawnType[] _flashResistantBosses =
    [
        ESainWildSpawnType.bossTagilla,
        ESainWildSpawnType.bossTagillaAgro,
        ESainWildSpawnType.bossKilla,
        ESainWildSpawnType.bossKillaAgro,
    ];

    private const float FLASH_RESISTANT_DISORIENTATION = 0.25f;
    private const float FLASH_RESISTANT_DURATION = 0.5f;

    private static void ApplyFlashResistantBosses(this Dictionary<ESainWildSpawnType, SAINSettingsGroupClass> botSettings)
    {
        foreach (ESainWildSpawnType type in _flashResistantBosses)
        {
            if (!botSettings.TryGetValue(type, out var group))
            {
                continue;
            }

            foreach (var pair in group.Settings)
            {
                pair.Value.Look.FlashDisorientation = FLASH_RESISTANT_DISORIENTATION;
                pair.Value.Look.FlashDurationMulti = FLASH_RESISTANT_DURATION;
            }
        }
    }

    private static void ApplyBase(this GlobalSettingsClass global, Dictionary<ESainWildSpawnType, SAINSettingsGroupClass> botSettings)
    {
        // On Default the global multipliers are all 1, and each bot type's own number is the whole story. The other presets scale from there.
        global.Shoot.BOT_RECOIL_COEF = 1f;
        global.Difficulty.ScatteringCoef = 1f;
        global.Difficulty.ACCURACY_SPEED_COEF = 1f;

        // Default should feel like smarter bots than the game's, not quicker ones: no extra aim speed, and never an instant snap.
        global.Aiming.AimDownSightsAimTimeMultiplier = 1f;
        global.Aiming.MinAimTime = 0.3f;

        // Most headshots are strays from shots at the chest and the arms, so aim lower and nearer the middle.
        global.Aiming.AimTarget.Weights.Chest = 3f;
        global.Aiming.AimTarget.Weights.Stomach = 5f;
        global.Aiming.AimTarget.Weights.Arms = 0.3f;
        global.Aiming.AimTarget.AimPointSpread = 0.5f;

        botSettings.ApplyFlashResistantBosses();

        foreach (var botsetting in botSettings)
        {
            var settings = botsetting.Value.Settings;
            var easy = settings[ESainBotDifficulty.easy];
            var normal = settings[ESainBotDifficulty.normal];
            var hard = settings[ESainBotDifficulty.hard];
            var impossible = settings[ESainBotDifficulty.impossible];

            foreach (var difficulty in settings.Values)
            {
                difficulty.Shoot.RecoilMultiplier = 0.35f;
                difficulty.Difficulty.ScatteringCoef = 0.75f;
            }

            easy.Move.LEAN_TOGGLE = true;
            normal.Move.LEAN_TOGGLE = true;
            hard.Move.LEAN_TOGGLE = true;
            impossible.Move.LEAN_TOGGLE = true;

            easy.Move.STRAFE_SPEED = 0.55f;
            normal.Move.STRAFE_SPEED = 0.75f;
            hard.Move.STRAFE_SPEED = 0.8f;
            impossible.Move.STRAFE_SPEED = 1f;

            easy.Core.VisibleAngle = 120f;
            normal.Core.VisibleAngle = 150f;
            hard.Core.VisibleAngle = 170f;
            impossible.Core.VisibleAngle = 180f;

            // The game has about 140 m for nearly every type.
            easy.Core.VisibleDistance = 130f;
            normal.Core.VisibleDistance = 150f;
            hard.Core.VisibleDistance = 165f;
            impossible.Core.VisibleDistance = 180f;

            easy.Aiming.FasterCQBReactions = false;
            normal.Aiming.FasterCQBReactions = true;
            hard.Aiming.FasterCQBReactions = true;
            impossible.Aiming.FasterCQBReactions = true;

            easy.Aiming.AimForHead = false;
            normal.Aiming.AimForHead = false;
            hard.Aiming.AimForHead = false;
            impossible.Aiming.AimForHead = false;

            easy.Aiming.AimForHeadChance = 1;
            normal.Aiming.AimForHeadChance = 10f;
            hard.Aiming.AimForHeadChance = 33f;
            impossible.Aiming.AimForHeadChance = 50f;

            switch (botsetting.Key)
            {
                case ESainWildSpawnType.gifter:
                    easy.Move.STRAFE_SPEED = 1f;
                    normal.Move.STRAFE_SPEED = 1f;
                    hard.Move.STRAFE_SPEED = 1f;
                    impossible.Move.STRAFE_SPEED = 1f;
                    easy.Aiming.AimForHead = true;
                    normal.Aiming.AimForHead = true;
                    hard.Aiming.AimForHead = true;
                    impossible.Aiming.AimForHead = true;
                    break;

                case ESainWildSpawnType.pmcBEAR:
                case ESainWildSpawnType.pmcUSEC:

                    easy.Move.LEAN_TOGGLE = true;
                    normal.Move.LEAN_TOGGLE = true;
                    hard.Move.LEAN_TOGGLE = true;
                    impossible.Move.LEAN_TOGGLE = true;

                    easy.Move.STRAFE_SPEED = 0.55f;
                    normal.Move.STRAFE_SPEED = 0.75f;
                    hard.Move.STRAFE_SPEED = 0.8f;
                    impossible.Move.STRAFE_SPEED = 1f;

                    easy.Core.VisibleAngle = 150f;
                    normal.Core.VisibleAngle = 160f;
                    hard.Core.VisibleAngle = 170f;
                    impossible.Core.VisibleAngle = 180f;

                    easy.Core.VisibleDistance = 160f;
                    normal.Core.VisibleDistance = 180f;
                    hard.Core.VisibleDistance = 200f;
                    impossible.Core.VisibleDistance = 220f;

                    foreach (var difficulty in settings.Values)
                    {
                        difficulty.Aiming.FIRST_CONTACT_ADD_SEC = 0.75f; // the game's
                        difficulty.Aiming.COEF_IF_MOVE = 1f;
                        difficulty.Aiming.FasterCQBReactions = false;
                    }

                    break;

                case ESainWildSpawnType.assault:
                case ESainWildSpawnType.assaultGroup:
                case ESainWildSpawnType.cursedAssault:
                case ESainWildSpawnType.test:
                case ESainWildSpawnType.crazyAssaultEvent:

                    easy.Move.STRAFE_SPEED = 0.5f;
                    normal.Move.STRAFE_SPEED = 0.55f;
                    hard.Move.STRAFE_SPEED = 0.6f;
                    impossible.Move.STRAFE_SPEED = 0.65f;

                    easy.Core.GainSightCoef = 0.7f;
                    normal.Core.GainSightCoef = 0.7f;
                    hard.Core.GainSightCoef = 0.7f;
                    impossible.Core.GainSightCoef = 0.7f;

                    // They'd hit far less than the game's own Scavs without these: a tighter spread, an aim that settles while they keep at it (0.85 in the game's files),
                    // and a third of the kick. Their guns and low skill gave them three times a PMC's.
                    easy.Difficulty.ScatteringCoef = 0.52f;
                    normal.Difficulty.ScatteringCoef = 0.52f;
                    hard.Difficulty.ScatteringCoef = 0.52f;
                    impossible.Difficulty.ScatteringCoef = 0.52f;
                    easy.Aiming.MAX_AIMING_UPGRADE_BY_TIME = 0.2f;
                    normal.Aiming.MAX_AIMING_UPGRADE_BY_TIME = 0.2f;
                    hard.Aiming.MAX_AIMING_UPGRADE_BY_TIME = 0.2f;
                    impossible.Aiming.MAX_AIMING_UPGRADE_BY_TIME = 0.2f;
                    easy.Shoot.RecoilMultiplier = 0.1f;
                    normal.Shoot.RecoilMultiplier = 0.1f;
                    hard.Shoot.RecoilMultiplier = 0.1f;
                    impossible.Shoot.RecoilMultiplier = 0.1f;

                    easy.Core.VisibleAngle = 120f;
                    normal.Core.VisibleAngle = 135f;
                    hard.Core.VisibleAngle = 140f;
                    impossible.Core.VisibleAngle = 150f;

                    easy.Core.VisibleDistance = 100f;
                    normal.Core.VisibleDistance = 125f;
                    hard.Core.VisibleDistance = 150f;
                    impossible.Core.VisibleDistance = 200f;

                    easy.Aiming.FasterCQBReactions = false;
                    normal.Aiming.FasterCQBReactions = false;
                    hard.Aiming.FasterCQBReactions = false;
                    impossible.Aiming.FasterCQBReactions = false;

                    easy.Move.LEAN_TOGGLE = false;
                    normal.Move.LEAN_TOGGLE = false;
                    hard.Move.LEAN_TOGGLE = false;
                    impossible.Move.LEAN_TOGGLE = false;

                    break;

                case ESainWildSpawnType.arenaFighter:
                case ESainWildSpawnType.arenaFighterEvent:
                case ESainWildSpawnType.pmcBot:
                case ESainWildSpawnType.exUsec:

                    easy.Move.STRAFE_SPEED = 0.55f;
                    normal.Move.STRAFE_SPEED = 0.75f;
                    hard.Move.STRAFE_SPEED = 0.8f;
                    impossible.Move.STRAFE_SPEED = 1f;

                    break;

                case ESainWildSpawnType.bossTest:
                case ESainWildSpawnType.bossBoar:
                case ESainWildSpawnType.bossBoarSniper:
                case ESainWildSpawnType.bossSanitar:
                case ESainWildSpawnType.bossGluhar:
                case ESainWildSpawnType.bossBully:

                    easy.Move.STRAFE_SPEED = 0.55f;
                    normal.Move.STRAFE_SPEED = 0.75f;
                    hard.Move.STRAFE_SPEED = 0.8f;
                    impossible.Move.STRAFE_SPEED = 1f;

                    break;

                case ESainWildSpawnType.bossKilla:
                case ESainWildSpawnType.bossKillaAgro:
                case ESainWildSpawnType.bossTagilla:
                case ESainWildSpawnType.bossTagillaAgro:
                case ESainWildSpawnType.bossKolontay:

                    easy.Shoot.FireratMulti = 2f;
                    normal.Shoot.FireratMulti = 2f;
                    hard.Shoot.FireratMulti = 2f;
                    impossible.Shoot.FireratMulti = 2f;

                    easy.Difficulty.ScatteringCoef = 0.38f;
                    normal.Difficulty.ScatteringCoef = 0.38f;
                    hard.Difficulty.ScatteringCoef = 0.38f;
                    impossible.Difficulty.ScatteringCoef = 0.38f;

                    break;

                case ESainWildSpawnType.bossKojaniy:
                case ESainWildSpawnType.bossPartisan:

                    easy.Difficulty.ScatteringCoef = 0.38f;
                    normal.Difficulty.ScatteringCoef = 0.38f;
                    hard.Difficulty.ScatteringCoef = 0.38f;
                    impossible.Difficulty.ScatteringCoef = 0.38f;

                    break;

                case ESainWildSpawnType.followerTest:
                case ESainWildSpawnType.followerBully:
                case ESainWildSpawnType.followerGluharSnipe:
                case ESainWildSpawnType.followerGluharScout:
                case ESainWildSpawnType.followerGluharSecurity:
                case ESainWildSpawnType.followerGluharAssault:
                case ESainWildSpawnType.followerSanitar:
                case ESainWildSpawnType.followerTagilla:
                case ESainWildSpawnType.tagillaHelperAgro:
                case ESainWildSpawnType.followerKojaniy:
                case ESainWildSpawnType.followerBoar:
                case ESainWildSpawnType.followerBoarClose1:
                case ESainWildSpawnType.followerBoarClose2:
                case ESainWildSpawnType.followerKolontayAssault:
                case ESainWildSpawnType.followerKolontaySecurity:

                    easy.Move.STRAFE_SPEED = 0.55f;
                    normal.Move.STRAFE_SPEED = 0.75f;
                    hard.Move.STRAFE_SPEED = 0.8f;
                    impossible.Move.STRAFE_SPEED = 1f;

                    break;

                case ESainWildSpawnType.sectantWarrior:
                case ESainWildSpawnType.sectantPriest:
                case ESainWildSpawnType.sectactPriestEvent:
                    easy.Move.STRAFE_SPEED = 1f;
                    normal.Move.STRAFE_SPEED = 1f;
                    hard.Move.STRAFE_SPEED = 1f;
                    impossible.Move.STRAFE_SPEED = 1f;

                    break;

                case ESainWildSpawnType.bossKnight:
                case ESainWildSpawnType.followerBigPipe:
                case ESainWildSpawnType.followerBirdEye:

                    easy.Move.STRAFE_SPEED = 1f;
                    normal.Move.STRAFE_SPEED = 1f;
                    hard.Move.STRAFE_SPEED = 1f;
                    impossible.Move.STRAFE_SPEED = 1f;

                    easy.Aiming.AimForHead = true;
                    normal.Aiming.AimForHead = true;
                    hard.Aiming.AimForHead = true;
                    impossible.Aiming.AimForHead = true;

                    easy.Aiming.FasterCQBReactions = true;
                    normal.Aiming.FasterCQBReactions = true;
                    hard.Aiming.FasterCQBReactions = true;
                    impossible.Aiming.FasterCQBReactions = true;

                    easy.Difficulty.ScatteringCoef = 0.38f;
                    normal.Difficulty.ScatteringCoef = 0.38f;
                    hard.Difficulty.ScatteringCoef = 0.38f;
                    impossible.Difficulty.ScatteringCoef = 0.38f;

                    easy.Difficulty.AggressionCoef = 2f;
                    normal.Difficulty.AggressionCoef = 2f;
                    hard.Difficulty.AggressionCoef = 2f;
                    impossible.Difficulty.AggressionCoef = 2f;

                    easy.Aiming.AimForHeadChance = 15;
                    normal.Aiming.AimForHeadChance = 25f;
                    hard.Aiming.AimForHeadChance = 35f;
                    impossible.Aiming.AimForHeadChance = 50f;
                    break;

#if SPT5
                // Like Scavs, they start wide and never settle their aim without this.
                case ESainWildSpawnType.sentry:

                    easy.Difficulty.ScatteringCoef = 0.52f;
                    normal.Difficulty.ScatteringCoef = 0.52f;
                    hard.Difficulty.ScatteringCoef = 0.52f;
                    impossible.Difficulty.ScatteringCoef = 0.52f;
                    easy.Aiming.MAX_AIMING_UPGRADE_BY_TIME = 0.4f;
                    normal.Aiming.MAX_AIMING_UPGRADE_BY_TIME = 0.4f;
                    hard.Aiming.MAX_AIMING_UPGRADE_BY_TIME = 0.4f;
                    impossible.Aiming.MAX_AIMING_UPGRADE_BY_TIME = 0.4f;

                    break;

                // The game doesn't let them lie down in cover either.
                case ESainWildSpawnType.bossWedge:
                case ESainWildSpawnType.bossWedgeLab:
                case ESainWildSpawnType.followerWedgeLab:

                    easy.Move.PRONE_TOGGLE = false;
                    normal.Move.PRONE_TOGGLE = false;
                    hard.Move.PRONE_TOGGLE = false;
                    impossible.Move.PRONE_TOGGLE = false;

                    break;

#endif
                case ESainWildSpawnType.marksman:
                case ESainWildSpawnType.bossZryachiy:
                case ESainWildSpawnType.followerZryachiy:
                case ESainWildSpawnType.peacefullZryachiyEvent:
                case ESainWildSpawnType.ravangeZryachiyEvent:
                case ESainWildSpawnType.shooterBTR:
                case ESainWildSpawnType.spiritWinter:
                case ESainWildSpawnType.spiritSpring:
                case ESainWildSpawnType.peacemaker:
                case ESainWildSpawnType.skier:
                case ESainWildSpawnType.sectantPredvestnik:
                case ESainWildSpawnType.sectantPrizrak:
                case ESainWildSpawnType.sectantOni:
                case ESainWildSpawnType.infectedAssault:
                case ESainWildSpawnType.infectedPmc:
                case ESainWildSpawnType.infectedCivil:
                case ESainWildSpawnType.infectedLaborant:
                case ESainWildSpawnType.infectedTagilla:
                    break;

                default:
                    break;
            }

            // These lost far more fights than the game's own. Tighter spread and less kick, on all difficulties.
            if (NeedsSteadierAim(botsetting.Key))
            {
                foreach (var difficulty in settings.Values)
                {
                    difficulty.Difficulty.ScatteringCoef = 0.3f;
                    difficulty.Shoot.RecoilMultiplier = 0.14f;

                    // Most of their error comes from turning, which spread doesn't touch, and bosses never settled their aim at all. Rogues hardly have any.
                    if (botsetting.Key != ESainWildSpawnType.exUsec)
                    {
                        difficulty.Aiming.MAX_AIMING_UPGRADE_BY_TIME = Math.Min(difficulty.Aiming.MAX_AIMING_UPGRADE_BY_TIME, 0.3f);
                        difficulty.Difficulty.PRECISION_SPEED_COEF = 2f;
                    }
                }
            }

            // Past 50 m they fire single shots with a wait between them that grows with the distance, and lost to the game's own bots there. Half the wait.
            if (NeedsSteadierAim(botsetting.Key) || StrongInTheGame(botsetting.Key))
            {
                foreach (var difficulty in settings.Values)
                {
                    difficulty.Shoot.FireratMulti = 3f;
                }
            }

            // Already strong in the game, but SAIN's own kick made them kill slower than there. Less of it, and they settle a bit faster.
            if (StrongInTheGame(botsetting.Key))
            {
                foreach (var difficulty in settings.Values)
                {
                    difficulty.Shoot.RecoilMultiplier = 0.1f;
                    difficulty.Difficulty.PRECISION_SPEED_COEF = 2f;
                    difficulty.Aiming.MAX_AIMING_UPGRADE_BY_TIME = Math.Min(difficulty.Aiming.MAX_AIMING_UPGRADE_BY_TIME, 0.15f);
                    difficulty.Core.VisibleAngle = Math.Max(difficulty.Core.VisibleAngle, 170f);
                }
            }

#if SPT5
            // The normal Wedge is only just quicker than the game's, so a little less kick is enough.
            if (botsetting.Key == ESainWildSpawnType.bossWedge)
            {
                foreach (var difficulty in settings.Values)
                {
                    difficulty.Shoot.RecoilMultiplier = 0.25f;
                }
            }

#endif
            // Every type has to be a bit harder than the game's own. These weren't yet.
            foreach (var difficulty in settings.Values)
            {
                LiftWeakTypes(botsetting.Key, difficulty);
                LiftAboveGame(botsetting.Key, difficulty);
                SlowFirstShot(botsetting.Key, difficulty);
            }

            if (LongSight(botsetting.Key) is { } distance)
            {
                foreach (var difficulty in settings.Values)
                {
                    difficulty.Core.VisibleDistance = distance;
                }
            }
        }
    }

    private static bool BestInTheGame(ESainWildSpawnType type)
    {
        return type
            is ESainWildSpawnType.bossKnight
                or ESainWildSpawnType.followerBigPipe
                or ESainWildSpawnType.followerBirdEye
#if SPT5
                or ESainWildSpawnType.blackDivision
                or ESainWildSpawnType.pmcBotBlackDiv
                or ESainWildSpawnType.pmcBotBlackDivSeason
                or ESainWildSpawnType.bossBullyBlackDiv
                or ESainWildSpawnType.followerBullyBlackDiv
#endif
            ;
    }

    // SAIN's aim bonuses made these fire in about half the time the game's own take, and in 0.35 s up close. PMCs and scavs have their own values.
    private static void SlowFirstShot(ESainWildSpawnType type, SAINSettingsClass difficulty)
    {
        if (
            type
            is ESainWildSpawnType.pmcUSEC
                or ESainWildSpawnType.pmcBEAR
                or ESainWildSpawnType.assault
                or ESainWildSpawnType.assaultGroup
                or ESainWildSpawnType.cursedAssault
                or ESainWildSpawnType.crazyAssaultEvent
                or ESainWildSpawnType.gifter
        )
        {
            return;
        }

        difficulty.Aiming.FIRST_CONTACT_ADD_SEC = Math.Min(difficulty.Aiming.FIRST_CONTACT_ADD_SEC + (BestInTheGame(type) && type != ESainWildSpawnType.bossKnight ? 0.1f : 0.25f), 1f);
        difficulty.Aiming.FasterCQBReactionsMinimum = Math.Max(difficulty.Aiming.FasterCQBReactionsMinimum, 0.75f);
    }

    // The game's own versions of these are very good. They were level with those or just below, and Default may never be the easier one.
    private static void LiftAboveGame(ESainWildSpawnType type, SAINSettingsClass difficulty)
    {
        bool best = BestInTheGame(type);
        bool lift =
            best
            || StrongInTheGame(type)
            || type
                is ESainWildSpawnType.exUsec
                    or ESainWildSpawnType.bossSanitar
                    or ESainWildSpawnType.followerBully
                    or ESainWildSpawnType.followerKojaniy
                    or ESainWildSpawnType.followerBoarClose1
                    or ESainWildSpawnType.followerBoarClose2
#if SPT5
                    or ESainWildSpawnType.exUsecFree
                    or ESainWildSpawnType.bossWedge
                    or ESainWildSpawnType.bossScourgeEventLab
                    or ESainWildSpawnType.followerScourgeEventLab
                    or ESainWildSpawnType.vsRF
                    or ESainWildSpawnType.vsRFSniper
#endif
            ;
        if (type == ESainWildSpawnType.bossBully)
        {
            difficulty.Aiming.MAX_AIMING_UPGRADE_BY_TIME = Math.Min(difficulty.Aiming.MAX_AIMING_UPGRADE_BY_TIME, 0.15f);
        }

        if (!lift)
        {
            return;
        }

        difficulty.Aiming.OverrideAimTargetWeights = true;
        difficulty.Aiming.AimTargetWeights.Set(best ? 7f : 5f, best ? 1.5f : 3f, 0.2f, best ? 0.2f : 0.5f, 0.3f);
        difficulty.Aiming.MAX_AIMING_UPGRADE_BY_TIME = Math.Min(difficulty.Aiming.MAX_AIMING_UPGRADE_BY_TIME, best ? 0.02f : 0.04f);
        difficulty.Difficulty.GainSightCoef *= best ? 2.5f : 1.4f;
        if (best)
        {
            // Shorter bursts, less kick to fight.
            difficulty.Difficulty.VisibleDistCoef *= 1.4f;
            difficulty.Shoot.BurstMulti = 1f;
        }

        difficulty.Mind.WeaponProficiency = Math.Max(difficulty.Mind.WeaponProficiency, 0.9f);
    }

    private static void LiftWeakTypes(ESainWildSpawnType type, SAINSettingsClass difficulty)
    {
        switch (type)
        {
            case ESainWildSpawnType.crazyAssaultEvent:
            case ESainWildSpawnType.cursedAssault:
            case ESainWildSpawnType.gifter:
                difficulty.Shoot.RecoilMultiplier = 0.07f;
                difficulty.Shoot.FireratMulti = 3f;
                difficulty.Aiming.MAX_AIMING_UPGRADE_BY_TIME = 0.05f;
                difficulty.Aiming.FirstShotsMiss = false;
                difficulty.Difficulty.ScatteringCoef = 0.3f;
                difficulty.Difficulty.PRECISION_SPEED_COEF = 3f;
                difficulty.Core.VisibleAngle = 180f;
                break;

            case ESainWildSpawnType.pmcBEAR:
            case ESainWildSpawnType.pmcUSEC:
                // SAIN's aim bonuses made them fire in half the time the game's own take. Slower to the first shot, steadier after it.
                difficulty.Aiming.FIRST_CONTACT_ADD_SEC = 1f;
                difficulty.Difficulty.ACCURACY_SPEED_COEF = 1.5f;
                difficulty.Aiming.MAX_AIMING_UPGRADE_BY_TIME = Math.Min(difficulty.Aiming.MAX_AIMING_UPGRADE_BY_TIME, 0.1f);
                difficulty.Difficulty.PRECISION_SPEED_COEF = 1.5f;
                break;

            // The game's Birdeye barely misses at any range.
            case ESainWildSpawnType.followerBirdEye:
                difficulty.Shoot.RecoilMultiplier = 0f;
                difficulty.Aiming.MAX_AIMING_UPGRADE_BY_TIME = 0.02f;
                difficulty.Difficulty.ScatteringCoef = 0.11f;
                difficulty.Difficulty.PRECISION_SPEED_COEF = 3f;
                difficulty.Core.AccuratySpeed = 0.05f;
                difficulty.Core.VisibleAngle = 180f;
                break;

            case ESainWildSpawnType.followerBully:
            case ESainWildSpawnType.followerBoarClose1:
            case ESainWildSpawnType.followerBoarClose2:
            case ESainWildSpawnType.followerKojaniy:
            case ESainWildSpawnType.followerBigPipe:
            case ESainWildSpawnType.sectantPriest:
            case ESainWildSpawnType.arenaFighterEvent:
#if SPT5
            case ESainWildSpawnType.vsRF:
            case ESainWildSpawnType.vsRFSniper:
            case ESainWildSpawnType.blackDivision:
            case ESainWildSpawnType.pmcBotBlackDiv:
            case ESainWildSpawnType.pmcBotBlackDivSeason:
            case ESainWildSpawnType.bossBullyBlackDiv:
            case ESainWildSpawnType.followerBullyBlackDiv:
#endif
                difficulty.Aiming.MAX_AIMING_UPGRADE_BY_TIME = 0.08f;
                difficulty.Difficulty.PRECISION_SPEED_COEF = 3f;
                difficulty.Core.VisibleAngle = 180f;
                break;

            case ESainWildSpawnType.bossKnight:
                difficulty.Shoot.RecoilMultiplier = 0.04f;
                difficulty.Aiming.MAX_AIMING_UPGRADE_BY_TIME = 0.05f;
                difficulty.Difficulty.PRECISION_SPEED_COEF = 3f;
                difficulty.Core.VisibleAngle = 180f;
                break;

            case ESainWildSpawnType.followerTagilla:
            case ESainWildSpawnType.tagillaHelperAgro:
                difficulty.Aiming.FirstShotsMiss = false;
                break;

#if SPT5
            case ESainWildSpawnType.bossScourgeEventLab:
            case ESainWildSpawnType.followerScourgeEventLab:
                difficulty.Aiming.MAX_AIMING_UPGRADE_BY_TIME = 0.4f;
                difficulty.Shoot.FireratMulti = 3f;
                break;

            case ESainWildSpawnType.bossWedge:
                difficulty.Aiming.MAX_AIMING_UPGRADE_BY_TIME = 0.5f;
                break;
#endif
        }
    }

    private static bool StrongInTheGame(ESainWildSpawnType type)
    {
        return type
            is ESainWildSpawnType.bossKnight
                or ESainWildSpawnType.followerBigPipe
                or ESainWildSpawnType.followerBirdEye
                or ESainWildSpawnType.bossKilla
                or ESainWildSpawnType.bossKillaAgro
                or ESainWildSpawnType.bossTagilla
                or ESainWildSpawnType.bossTagillaAgro
                or ESainWildSpawnType.followerTagilla
                or ESainWildSpawnType.tagillaHelperAgro
                or ESainWildSpawnType.bossKolontay
#if SPT5
                or ESainWildSpawnType.bossWedgeLab
                or ESainWildSpawnType.followerWedgeLab
#endif
                or ESainWildSpawnType.sectantWarrior
                or ESainWildSpawnType.sectantPriest
                or ESainWildSpawnType.arenaFighterEvent;
    }

    // Soldiers, and the bosses and guards who aren't already strong. Not the Goons, Killa, Tagilla or Kolontay.
    private static bool NeedsSteadierAim(ESainWildSpawnType type)
    {
        switch (type)
        {
            case ESainWildSpawnType.pmcBot:
            case ESainWildSpawnType.exUsec:
            case ESainWildSpawnType.bossBully:
            case ESainWildSpawnType.bossSanitar:
            case ESainWildSpawnType.bossGluhar:
            case ESainWildSpawnType.bossBoar:
            case ESainWildSpawnType.bossKojaniy:
            case ESainWildSpawnType.bossPartisan:
            case ESainWildSpawnType.followerBully:
            case ESainWildSpawnType.followerGluharSnipe:
            case ESainWildSpawnType.followerGluharScout:
            case ESainWildSpawnType.followerGluharSecurity:
            case ESainWildSpawnType.followerGluharAssault:
            case ESainWildSpawnType.followerSanitar:
            case ESainWildSpawnType.followerKojaniy:
            case ESainWildSpawnType.followerBoar:
            case ESainWildSpawnType.followerBoarClose1:
            case ESainWildSpawnType.followerBoarClose2:
            case ESainWildSpawnType.followerKolontayAssault:
            case ESainWildSpawnType.followerKolontaySecurity:
#if SPT5
            case ESainWildSpawnType.blackDivision:
            case ESainWildSpawnType.pmcBotBlackDiv:
            case ESainWildSpawnType.pmcBotBlackDivSeason:
            case ESainWildSpawnType.bossBullyBlackDiv:
            case ESainWildSpawnType.followerBullyBlackDiv:
            case ESainWildSpawnType.vsRF:
            case ESainWildSpawnType.vsRFSniper:
            case ESainWildSpawnType.vsRFFight:
            case ESainWildSpawnType.sentry:
            case ESainWildSpawnType.exUsecFree:
#endif
                return true;

            default:
                return false;
        }
    }

    private static bool MovesLikePmc(ESainWildSpawnType type)
    {
        return type.IsPMC()
#if SPT5
            || type
                is ESainWildSpawnType.blackDivision
                    or ESainWildSpawnType.pmcBotBlackDiv
                    or ESainWildSpawnType.vsRF
                    or ESainWildSpawnType.vsRFSniper
                    or ESainWildSpawnType.sentry
#endif
            || type
                is ESainWildSpawnType.exUsec
                    or ESainWildSpawnType.pmcBot
                    or ESainWildSpawnType.arenaFighter
                    or ESainWildSpawnType.arenaFighterEvent;
    }

    // Types that see further than the rest in the game, on every difficulty.
    private static float? LongSight(ESainWildSpawnType type)
    {
        return type switch
        {
            ESainWildSpawnType.bossZryachiy or ESainWildSpawnType.followerZryachiy => 380f,
            ESainWildSpawnType.gifter or ESainWildSpawnType.spiritSpring => 260f,
            ESainWildSpawnType.followerBirdEye => 250f,
            ESainWildSpawnType.exUsec => 225f,
            ESainWildSpawnType.followerBigPipe or ESainWildSpawnType.bossKojaniy or ESainWildSpawnType.followerKojaniy => 170f,
            _ => null,
        };
    }

    private static void ApplyHarderPMCs(this Dictionary<ESainWildSpawnType, SAINSettingsGroupClass> botSettings)
    {
        foreach (var botsetting in botSettings)
        {
            if (botsetting.Key == ESainWildSpawnType.pmcUSEC || botsetting.Key == ESainWildSpawnType.pmcBEAR)
            {
                var pmcSettings = botsetting.Value.Settings;

                // Set for all difficulties
                foreach (var diff in pmcSettings.Values)
                {
                    diff.Aiming.FIRST_CONTACT_ADD_SEC = 0.7f;
                    diff.Aiming.FasterCQBReactions = true;
                    diff.Aiming.FirstShotsMiss = false;
                    //diff.Core.ScatteringPerMeter = 0.03f;
                    //diff.Core.ScatteringClosePerMeter = 0.080f;
                    diff.Mind.WeaponProficiency = 0.85f;
                    diff.Shoot.RecoilMultiplier *= 0.6f;
                    diff.Aiming.OverrideAimTargetWeights = true;
                    diff.Aiming.AimTargetWeights.Set(5f, 3f, 0.2f, 0.6f, 0.4f);
                    diff.Difficulty.ScatteringCoef = 0.45f;
                    diff.Difficulty.PRECISION_SPEED_COEF = 2f;
                    diff.Difficulty.ACCURACY_SPEED_COEF = 0.8f;
                    diff.Difficulty.GainSightCoef = 1.25f;
                    diff.Difficulty.VisibleDistCoef = 1.25f;
                    diff.Difficulty.AggressionCoef = 1.2f;
                }

                // Easy ones are as strong as normal ones, see IsEasySameAsNormal.
                foreach (var difficulty in new[] { ESainBotDifficulty.easy, ESainBotDifficulty.normal })
                {
                    var normal = pmcSettings[difficulty];
                    normal.Aiming.FasterCQBReactionsDistance = 35f;
                    normal.Aiming.FasterCQBReactionsMinimum = 0.9f;
                    normal.Aiming.MAX_AIMING_UPGRADE_BY_TIME = 0.06f;
                    normal.Aiming.MAX_AIM_TIME = 1.35f;
                    normal.Aiming.BASE_HIT_AFFECTION_DELAY_SEC = 0.5f;
                }

                var hard = pmcSettings[ESainBotDifficulty.hard];
                hard.Aiming.FasterCQBReactionsDistance = 50f;
                hard.Aiming.FasterCQBReactionsMinimum = 0.85f;
                hard.Aiming.MAX_AIMING_UPGRADE_BY_TIME = 0.05f;
                hard.Aiming.MAX_AIM_TIME = 1.15f;
                hard.Aiming.BASE_HIT_AFFECTION_DELAY_SEC = 0.35f;

                var impossible = pmcSettings[ESainBotDifficulty.impossible];
                impossible.Aiming.FasterCQBReactionsDistance = 60f;
                impossible.Aiming.FasterCQBReactionsMinimum = 0.8f;
                impossible.Aiming.MAX_AIMING_UPGRADE_BY_TIME = 0.04f;
                impossible.Aiming.MAX_AIM_TIME = 1.0f;
                impossible.Aiming.BASE_HIT_AFFECTION_DELAY_SEC = 0.25f;
            }
        }
    }

    // The slower start is for Default and the easier presets.
    // Quicker than Default, but slow enough that you can still react.
    private static void ApplyQuickFirstShots(
        GlobalSettingsClass global,
        Dictionary<ESainWildSpawnType, SAINSettingsGroupClass> botSettings,
        float minimum,
        float wait,
        float pmcWait,
        float closeUp
    )
    {
        global.Aiming.AimDownSightsAimTimeMultiplier = 0.7f;
        global.Aiming.MinAimTime = minimum;
        foreach (var (type, bot) in botSettings)
        {
            float most = type is ESainWildSpawnType.pmcUSEC or ESainWildSpawnType.pmcBEAR ? pmcWait : wait;
            foreach (var setting in bot.Settings.Values)
            {
                setting.Aiming.FIRST_CONTACT_ADD_SEC = Math.Min(setting.Aiming.FIRST_CONTACT_ADD_SEC, most);
                setting.Aiming.FasterCQBReactionsMinimum = Math.Min(setting.Aiming.FasterCQBReactionsMinimum, closeUp);
                setting.Aiming.FirstShotsMiss = false;
            }
        }
    }

    // Default aims low on purpose. A shot in the chest kills twice as fast, so that's what the hard presets go for.
    private static void AimForTheChest(
        GlobalSettingsClass global,
        Dictionary<ESainWildSpawnType, SAINSettingsGroupClass> botSettings,
        float chest,
        float stomach,
        float arms,
        float legs,
        float head
    )
    {
        global.Aiming.AimTarget.Weights.Set(chest, stomach, arms, legs, head);
        foreach (var bot in botSettings.Values)
        {
            foreach (var setting in bot.Settings.Values)
            {
                setting.Aiming.OverrideAimTargetWeights = false;
            }
        }
    }

    private static void Set(this AimTargetWeights weights, float chest, float stomach, float arms, float legs, float head)
    {
        weights.Chest = chest;
        weights.Stomach = stomach;
        weights.Arms = arms;
        weights.Legs = legs;
        weights.Head = head;
    }

    private static void ApplyVeryHard(this GlobalSettingsClass global, Dictionary<ESainWildSpawnType, SAINSettingsGroupClass> botSettings)
    {
        ApplyBase(global, botSettings);

        // Once a bot is firing, recoil is most of its miss. Default has 1, so anything above that makes this preset the easier one.
        global.Shoot.BOT_RECOIL_COEF = 0.55f;
        global.Move.LONG_RANGE_SIDESTEP_PAUSE = 1.6f;
        global.Difficulty.ScatteringCoef = 0.5f;
        global.Difficulty.VisibleDistCoef = 1.25f;
        global.Difficulty.GainSightCoef = 1.5f;
        global.Difficulty.PRECISION_SPEED_COEF = 1.7f;
        global.Difficulty.ACCURACY_SPEED_COEF = 0.6f;

        botSettings.ApplyHarderPMCs();
        AimForTheChest(global, botSettings, 6f, 2f, 0.2f, 0.4f, 0.5f);
        ApplyQuickFirstShots(global, botSettings, 0.2f, 0.5f, 0.65f, 0.55f);

        foreach (var bot in botSettings)
        {
            bot.Value.DifficultyModifier = MathExt.Round100(MathExt.Clamp(bot.Value.DifficultyModifier * 1.33f, 1f, 2f));
            foreach (var setting in bot.Value.Settings)
            {
                setting.Value.Core.VisibleAngle = Math.Max(setting.Value.Core.VisibleAngle, 170f);
                setting.Value.Shoot.FireratMulti = Math.Clamp(setting.Value.Shoot.FireratMulti * 1.33f, 2f, 3f);
                setting.Value.Shoot.BurstMulti = 2f;
                setting.Value.Mind.WeaponProficiency = Math.Max(setting.Value.Mind.WeaponProficiency, 0.75f);
                setting.Value.Aiming.MAX_AIMING_UPGRADE_BY_TIME = MathExt.Round100(setting.Value.Aiming.MAX_AIMING_UPGRADE_BY_TIME * 0.6f);
            }
        }

        foreach (var botsetting in botSettings)
        {
            if (botsetting.Key.IsBossOrFollower())
            {
                var settings = botsetting.Value.Settings;

                var easy = settings[ESainBotDifficulty.easy];
                easy.Move.STRAFE_SPEED = Math.Max(easy.Move.STRAFE_SPEED, 0.75f);

                var normal = settings[ESainBotDifficulty.normal];
                normal.Move.STRAFE_SPEED = Math.Max(normal.Move.STRAFE_SPEED, 0.85f);

                var hard = settings[ESainBotDifficulty.hard];
                hard.Move.STRAFE_SPEED = Math.Max(hard.Move.STRAFE_SPEED, 0.9f);

                var impossible = settings[ESainBotDifficulty.impossible];
                impossible.Move.STRAFE_SPEED = Math.Max(impossible.Move.STRAFE_SPEED, 1.0f);
            }

            if (MovesLikePmc(botsetting.Key))
            {
                var settings = botsetting.Value.Settings;

                var easy = settings[ESainBotDifficulty.easy];
                easy.Move.STRAFE_SPEED = 0.75f;

                var normal = settings[ESainBotDifficulty.normal];
                normal.Move.STRAFE_SPEED = 0.85f;

                var hard = settings[ESainBotDifficulty.hard];
                hard.Move.STRAFE_SPEED = 0.9f;

                var impossible = settings[ESainBotDifficulty.impossible];
                impossible.Move.STRAFE_SPEED = 1.0f;
            }

            if (botsetting.Key == ESainWildSpawnType.assault || botsetting.Key == ESainWildSpawnType.assaultGroup)
            {
                var settings = botsetting.Value.Settings;

                var easy = settings[ESainBotDifficulty.easy];
                easy.Move.STRAFE_SPEED = 0.65f;

                var normal = settings[ESainBotDifficulty.normal];
                normal.Move.STRAFE_SPEED = 0.7f;

                var hard = settings[ESainBotDifficulty.hard];
                hard.Move.STRAFE_SPEED = 0.75f;

                var impossible = settings[ESainBotDifficulty.impossible];
                impossible.Move.STRAFE_SPEED = 0.9f;
            }
        }
    }

    private static void ApplyImpossible(this GlobalSettingsClass global, Dictionary<ESainWildSpawnType, SAINSettingsGroupClass> botSettings)
    {
        ApplyBase(global, botSettings);

        global.Shoot.BOT_RECOIL_COEF = 0.15f;
        global.Move.LONG_RANGE_SIDESTEP_PAUSE = 1.3f;

        global.Difficulty.ScatteringCoef = 0.01f;
        global.Difficulty.VisibleDistCoef = 2.5f;
        global.Difficulty.GainSightCoef = 3f;
        global.Difficulty.PRECISION_SPEED_COEF = 5f;
        global.Difficulty.ACCURACY_SPEED_COEF = 0.1f;

        global.Look.NotLooking.NotLookingToggle = false;

        botSettings.ApplyHarderPMCs();
        AimForTheChest(global, botSettings, 8f, 1f, 0.1f, 0.2f, 2f);
        ApplyQuickFirstShots(global, botSettings, 0.12f, 0.3f, 0.35f, 0.28f);

        foreach (var bot in botSettings)
        {
            bot.Value.DifficultyModifier = MathExt.Round100(MathExt.Clamp(bot.Value.DifficultyModifier * 1.6f, 1.5f, 2f));
            foreach (var setting in bot.Value.Settings)
            {
                setting.Value.Core.VisibleAngle = 180f;
                setting.Value.Shoot.FireratMulti = 3f;
                setting.Value.Shoot.BurstMulti = 3f;
                setting.Value.Mind.WeaponProficiency = 1f;
                setting.Value.Aiming.MAX_AIMING_UPGRADE_BY_TIME = MathExt.Round100(Math.Min(setting.Value.Aiming.MAX_AIMING_UPGRADE_BY_TIME * 0.4f, 0.03f));
                setting.Value.Core.VisibleAngle = 180;
                setting.Value.Aiming.AimForHead = true;
                setting.Value.Aiming.AimForHeadChance = 66f;
            }
        }

        foreach (var botsetting in botSettings)
        {
            if (botsetting.Key.IsBossOrFollower())
            {
                var settings = botsetting.Value.Settings;

                var easy = settings[ESainBotDifficulty.easy];
                easy.Move.STRAFE_SPEED = Math.Max(easy.Move.STRAFE_SPEED, 0.85f);

                var normal = settings[ESainBotDifficulty.normal];
                normal.Move.STRAFE_SPEED = Math.Max(normal.Move.STRAFE_SPEED, 0.9f);

                var hard = settings[ESainBotDifficulty.hard];
                hard.Move.STRAFE_SPEED = Math.Max(hard.Move.STRAFE_SPEED, 1f);

                var impossible = settings[ESainBotDifficulty.impossible];
                impossible.Move.STRAFE_SPEED = Math.Max(impossible.Move.STRAFE_SPEED, 1.0f);
            }

            if (MovesLikePmc(botsetting.Key))
            {
                var settings = botsetting.Value.Settings;

                var easy = settings[ESainBotDifficulty.easy];
                easy.Move.STRAFE_SPEED = 0.75f;

                var normal = settings[ESainBotDifficulty.normal];
                normal.Move.STRAFE_SPEED = 0.9f;

                var hard = settings[ESainBotDifficulty.hard];
                hard.Move.STRAFE_SPEED = 1.0f;

                var impossible = settings[ESainBotDifficulty.impossible];
                impossible.Move.STRAFE_SPEED = 1.0f;
            }

            if (botsetting.Key == ESainWildSpawnType.assault || botsetting.Key == ESainWildSpawnType.assaultGroup)
            {
                var settings = botsetting.Value.Settings;

                var easy = settings[ESainBotDifficulty.easy];
                easy.Move.STRAFE_SPEED = 0.65f;

                var normal = settings[ESainBotDifficulty.normal];
                normal.Move.STRAFE_SPEED = 0.75f;

                var hard = settings[ESainBotDifficulty.hard];
                hard.Move.STRAFE_SPEED = 0.9f;

                var impossible = settings[ESainBotDifficulty.impossible];
                impossible.Move.STRAFE_SPEED = 1.0f;
            }
        }
    }
}
