using System;
using System.Collections.Generic;
using EFT;
using SAIN.Preset.Shared.Enums;

namespace SAIN.Helpers;

internal static class EnumValues
{
    internal static class WildSpawn
    {
        static WildSpawn()
        {
            Bosses = CheckAdd("boss");
            Followers = CheckAdd("follower");
        }

        private static List<WildSpawnType> CheckAdd(string search)
        {
            var list = new List<WildSpawnType>();
            foreach (WildSpawnType type in GetEnum<WildSpawnType>())
            {
                if (type.ToString().ToLower().StartsWith(search))
                {
                    list.Add(type);
                }
            }

            return list;
        }

        public static bool IsScav(WildSpawnType type)
        {
            return Array.IndexOf(Scavs, type) >= 0;
        }

        public static bool IsGoons(WildSpawnType type)
        {
            return Array.IndexOf(Goons, type) >= 0;
        }

        public static bool IsNormalBoss(WildSpawnType type)
        {
#if SPT5
            if (type == Povodyr && SeasonBackportLoaded)
            {
                return true;
            }
#endif
            return Array.IndexOf(NormalBosses, type) >= 0;
        }

        public static bool IsNormalFollower(WildSpawnType type)
        {
#if SPT5
            if (type is PovodyrGuard or Phantom or EolFollower && SeasonBackportLoaded)
            {
                return true;
            }
#endif
            return Array.IndexOf(NormalFollowers, type) >= 0;
        }

#if SPT5
        // SeasonBackport pre2 registers these roles at runtime, outside the 1.3.5 enum.
        private const WildSpawnType Povodyr = (WildSpawnType)86;
        private const WildSpawnType PovodyrGuard = (WildSpawnType)87;
        private const WildSpawnType Phantom = (WildSpawnType)88;
        private const WildSpawnType UntarPatrolman = (WildSpawnType)89;
        private const WildSpawnType UntarSecurity = (WildSpawnType)90;
        private const WildSpawnType UntarSniper = (WildSpawnType)91;
        private const WildSpawnType UntarQrf = (WildSpawnType)92;
        private const WildSpawnType EolFollower = (WildSpawnType)93;

        private static bool SeasonBackportLoaded =>
            BepInEx.Unity.IL2CPP.IL2CPPChainloader.Instance.Plugins.ContainsKey("com.sptushonka.seasonbackport.client");

        // Only borrow settings. Treating UNTAR snipers as Glukhar followers would also exclude them under Vanilla Followers.
        internal static WildSpawnType SeasonPresetType(WildSpawnType type)
        {
            if ((int)type is < 86 or > 93 || !SeasonBackportLoaded)
            {
                return type;
            }

            return type switch
            {
                Povodyr => WildSpawnType.bossGluhar,
                PovodyrGuard or EolFollower => WildSpawnType.followerGluharSecurity,
                Phantom => WildSpawnType.followerGluharScout,
                UntarPatrolman or UntarSecurity => WildSpawnType.exUsec,
                UntarSniper => WildSpawnType.followerGluharSnipe,
                UntarQrf => WildSpawnType.pmcBot,
                _ => type,
            };
        }
#endif

        public static bool IsLabyrinthBot(WildSpawnType type)
        {
            return Array.IndexOf(LabyrinthBots, type) >= 0;
        }

        public static bool IsSpecialBot(WildSpawnType type)
        {
            return Array.IndexOf(SpecialBots, type) >= 0;
        }

        public static bool IsAlwaysVanilla(WildSpawnType type)
        {
            return type.IsInfected() || System.Array.IndexOf(AlwaysVanilla, type) >= 0;
        }

        // Roles SAIN must never take over. Most have brains SAIN registers no layers on.
        public static WildSpawnType[] AlwaysVanilla =
        [
            WildSpawnType.marksman,
            WildSpawnType.bossBoarSniper,
            WildSpawnType.bossZryachiy,
            WildSpawnType.followerZryachiy,
            WildSpawnType.peacefullZryachiyEvent,
            WildSpawnType.ravangeZryachiyEvent,
            WildSpawnType.sectactPriestEvent,
            WildSpawnType.shooterBTR,
#if SPT5
            // On the server's strict exclusion list. The first two do share a brain name with a SAIN type (Scavs and Rogues).
            // Without this they lose their vanilla fight layers, get none of SAIN's and never shoot.
            WildSpawnType.assaultTutorial,
            WildSpawnType.vsRFFight,
            WildSpawnType.civilian,
            WildSpawnType.infectedScreamer,
#endif
        ];

        // Every role the game puts on the Assault or CursAssault brain, plus assaultGroup on the PMC brain.
        public static WildSpawnType[] Scavs =
        [
            WildSpawnType.assault,
            WildSpawnType.assaultGroup,
            WildSpawnType.cursedAssault,
            WildSpawnType.followerTest,
            WildSpawnType.test,
            WildSpawnType.spiritWinter,
            WildSpawnType.spiritSpring,
            WildSpawnType.peacemaker,
            WildSpawnType.skier,
        ];

        public static WildSpawnType[] Goons = [WildSpawnType.bossKnight, WildSpawnType.followerBigPipe, WildSpawnType.followerBirdEye];

        public static WildSpawnType[] LabyrinthBots =
        [
            WildSpawnType.bossTagillaAgro,
            WildSpawnType.bossKillaAgro,
            WildSpawnType.tagillaHelperAgro,
        ];

#if SPT5
        public static bool IsBlackDivision(WildSpawnType type)
        {
            return BlackDivision.Contains(type);
        }

        public static bool IsRUAF(WildSpawnType type)
        {
            return RUAF.Contains(type);
        }

        public static bool IsWedge(WildSpawnType type)
        {
            return Wedge.Contains(type);
        }

        // SPT 5.0 (game 1.3.5) roles, grouped for the Vanilla toggles.
        public static WildSpawnType[] BlackDivision =
        [
            WildSpawnType.blackDivision,
            WildSpawnType.pmcBotBlackDiv,
            WildSpawnType.pmcBotBlackDivSeason,
            WildSpawnType.bossBullyBlackDiv,
            WildSpawnType.followerBullyBlackDiv,
        ];

        public static WildSpawnType[] RUAF = [WildSpawnType.vsRF, WildSpawnType.vsRFSniper];

        public static WildSpawnType[] Wedge =
        [
            WildSpawnType.bossWedge,
            WildSpawnType.bossWedgeLab,
            WildSpawnType.followerWedgeLab,
            WildSpawnType.bossScourgeEventLab,
            WildSpawnType.followerScourgeEventLab,
        ];

#endif
        public static WildSpawnType[] SpecialBots = [WildSpawnType.crazyAssaultEvent, WildSpawnType.gifter];

        public static List<WildSpawnType> Bosses;
        public static List<WildSpawnType> Followers;

        public static WildSpawnType[] NormalBosses =
        [
            WildSpawnType.bossBully,
            WildSpawnType.bossGluhar,
            WildSpawnType.bossKojaniy,
            WildSpawnType.bossSanitar,
            WildSpawnType.bossTagilla,
            WildSpawnType.bossTest,
            WildSpawnType.bossKilla,
            WildSpawnType.bossBoar,
            WildSpawnType.bossKolontay,
            WildSpawnType.bossPartisan,
        ];

        public static WildSpawnType[] NormalFollowers =
        [
            WildSpawnType.followerBully,
            WildSpawnType.followerGluharAssault,
            WildSpawnType.followerGluharSecurity,
            WildSpawnType.followerGluharScout,
            WildSpawnType.followerGluharSnipe,
            WildSpawnType.followerKojaniy,
            WildSpawnType.followerSanitar,
            WildSpawnType.followerTagilla,
            WildSpawnType.followerBoar,
            WildSpawnType.followerBoarClose1,
            WildSpawnType.followerBoarClose2,
            WildSpawnType.followerKolontayAssault,
            WildSpawnType.followerKolontaySecurity,
        ];
    }

    public static T Parse<T>(string value)
    {
        return (T)Enum.Parse(typeof(T), value);
    }

    public static readonly BotDifficulty[] Difficulties =
    [
        BotDifficulty.easy,
        BotDifficulty.normal,
        BotDifficulty.hard,
        BotDifficulty.impossible,
    ];

    public static EWeaponClass ParseWeaponClass(string weaponClass)
    {
        if (Enum.TryParse(weaponClass, out EWeaponClass result))
        {
            return result;
        }

        Logger.LogError($"Weapon Class [{weaponClass}] does not exist in IWeaponClass Enum!");
        return EWeaponClass.Default;
    }

    public static T TryParse<T>(string _string)
        where T : struct, Enum
    {
        if (Enum.TryParse(_string, out T result))
        {
            return result;
        }

        Logger.LogError($"[{_string}] does not exist in [{typeof(T)}] Enum!");
        return default;
    }

    public static T[] GetEnum<T>()
    {
        return EnumCache<T>.Values;
    }

    private static class EnumCache<T>
    {
        public static readonly T[] Values = (T[])Enum.GetValues(typeof(T));
    }
}
