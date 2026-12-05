# Live Like Experience

Source: SAIN 4.3.1 folder preset. Base: `harderpmcs`.

## Translated

- GlobalSettings.Aiming.AimCenterMassGlobal=false (SAIN 4.3: per-bot switches decide) -> GlobalSettings.Aiming.AimTarget.Enabled=true
- BotSettings[*].Aiming.AimCenterMass=true -> OverrideAimTargetWeights=true with Head weight 0 (no headshots, as the 4.3 chest-height cap) for 36 bot types: arenaFighterEvent, assault, assaultGroup, bossBoar, bossBoarSniper, bossBully, bossGluhar, bossKilla, bossKillaAgro, bossKojaniy, bossKolontay, bossPartisan, bossSanitar, bossTagilla, bossTagillaAgro, crazyAssaultEvent, cursedAssault, exUsec, followerBoar, followerBoarClose1, followerBoarClose2, followerBully, followerGluharAssault, followerGluharScout, followerGluharSecurity, followerGluharSnipe, followerKojaniy, followerKolontayAssault, followerKolontaySecurity, followerSanitar, followerTagilla, gifter, pmcBot, sectantPriest, sectantWarrior, tagillaHelperAgro

## Dropped (no longer in SAIN 5.0)

- `BotSettings/Black Division Assault.json = "blackDivAssault" (bot type no longer exists)`
- `BotSettings/Black Division Breacher.json = "blackDivBreacher" (bot type no longer exists)`
- `BotSettings/Black Division Lead.json = "blackDivLead" (bot type no longer exists)`
- `BotSettings/Black Division Support.json = "blackDivSupport" (bot type no longer exists)`
- `BotSettings/Smuggler.json = "skier" (bot type no longer exists)`
- `GlobalSettings.Aiming.CenterMassVal = 0.3 (replaced by the body-part weights in Aiming.AimTarget)`
- `GlobalSettings.Hearing.HearingDistances.Caliber127x33 = 125.0 (caliber no longer in the game)`
- `GlobalSettings.Hearing.HearingDistances.Caliber9x18PMM = 125.0 (caliber no longer in the game)`

## New settings, filled with the current default

- `BotSettings[*].Settings.<difficulty>.Aiming.AimTargetWeights`
- `BotSettings[*].Settings.<difficulty>.Aiming.OverrideAimTargetWeights`
- `BotSettings[*].Settings.<difficulty>.Look.FlashDisorientation`
- `BotSettings[*].Settings.<difficulty>.Look.FlashDurationMulti`
- `GlobalSettings.Aiming.AimTarget`
- `GlobalSettings.General.LootingBots`
- `GlobalSettings.General.VanillaBots.VanillaLabyrinthBots`
- `GlobalSettings.General.VanillaBots.VanillaRaiders`
- `GlobalSettings.General.VanillaBots.VanillaSentries`
- `GlobalSettings.General.VanillaBots.VanillaSpecialBots`
- `GlobalSettings.Hearing.BaseSoundRange_Footstep`
- `GlobalSettings.Hearing.BaseSoundRange_Jump`
- `GlobalSettings.Hearing.BaseSoundRange_Sprint`
- `GlobalSettings.Look.Flashbang`

## Bot types the preset never had (SAIN uses its own default for them)

blackDivision, bossBullyBlackDiv, bossScourgeEventLab, bossWedge, bossWedgeLab, bossZryachiy, followerBullyBlackDiv, followerScourgeEventLab, followerWedgeLab, followerZryachiy, marksman, pmcBotBlackDiv, pmcBotBlackDivSeason, sentry, shooterBTR, vsRF, vsRFSniper
