# anOrangeDoggo - Challenging

Source: SAIN 4.4.0 folder preset. Base: `hard`.

## Translated

- GlobalSettings.Aiming.AimCenterMassGlobal=false -> GlobalSettings.Aiming.AimTarget.Enabled=false
- BotSettings[*].Aiming.AimCenterMass dropped: with the global switch off it did nothing; per-bot body-part choice is now Aiming.OverrideAimTargetWeights / AimTargetWeights

## Dropped (no longer in SAIN 5.0)

- `GlobalSettings.Aiming.CenterMassVal = 0.24 (replaced by the body-part weights in Aiming.AimTarget)`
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
- `GlobalSettings.Look.Flashbang`

## Bot types the preset never had (SAIN uses its own default for them)

blackDivision, bossBullyBlackDiv, bossScourgeEventLab, bossWedge, bossWedgeLab, bossZryachiy, followerBullyBlackDiv, followerScourgeEventLab, followerWedgeLab, followerZryachiy, marksman, pmcBotBlackDiv, pmcBotBlackDivSeason, sentry, shooterBTR, vsRF, vsRFSniper
