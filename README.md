# SAIN for SPT 4.1 and 5.0

Both builds of SAIN 5.0.0 RC4 share this source tree. Fums' port provides the IL2CPP implementation for SPT 5. Both targets include Combat Tactics from COMET, the [active preset API](docs/Active-preset.md) and controls for suppressive fire into bushes.

Want to help improve SAIN? See [how to contribute](contribution-rules.md) and the [repository rules](repo-rules.md). New community PRs go to `contributors`.

## Install

1. Choose the package and BigBrain release that match your SPT installation. Use BigBrain 1.5.0 or later on SPT 4.1.3+ and BigBrain 2.0.0 or later on SPT 5.
2. Close the game and server. Back up your settings and remove standalone COMET from both the plugins and server mods directories.
3. Copy the package's `BepInEx` and `SPT_Runtime` directories into your SPT folder. Keep the client and server on the same build. Only the 4.1 client ships Burst libraries.
4. Start the server and game. Press **F6** to open the server's preset editor in a browser. Select **Combat tactics** to change the difficulty or choose **Off** to use SAIN without COMET tactics.

[Combat Tactics settings](docs/Tactical-presets.md) cover opponent filters and scope. With **Limit AI vs AI** enabled, distant bots can fight without using the extra tactical decisions.

## Build and test

Use the .NET 10 SDK, PowerShell 7 and Python 3. Replace the sample paths below with your installations. The 4.1 build uses NuGet and the libraries in `References/`. For SPT 5, start the game once to generate the BepInEx interop assemblies. The server uses the matching DLLs from `SPT_Runtime`.

```powershell
dotnet build SAIN.slnx -c Release -p:SPTVersion=4.1
dotnet build SAIN.slnx -c Release -p:SPTVersion=5.0 -p:SPTPath='D:\Games\SPT5'
./Tests/Verify.ps1 -SPTVersion 4.1 -SPTPath 'D:\Games\SPT-4.1'
./Tests/Verify.ps1 -SPTVersion 5.0 -SPTPath 'D:\Games\SPT5'
./Tests/Integration/PackagedEditor/Verify.ps1 -SPTVersion 4.1
./Tests/Integration/PackagedEditor/Verify.ps1 -SPTVersion 5.0 -SPTPath 'D:\Games\SPT5'
```

The default target is 4.1. Release builds stage their packages in `Build/4.1/` and `Build/5.0/` and leave the game untouched. Debug builds use `Build/Debug/<version>/`.

Keep gameplay rules in shared code. Use `#if SPT5` around differences in the engine, native types and server contracts. MSBuild defines the symbol for 5.0. Run both [test suites](Tests/README.md) and check a DEV raid on each platform before distributing a change. The packaged editor test accepts `-FikaCore` for an optional local fixture.

## Building a release

From a clean checkout, run `python Tools/package_release.py v5.0.0-rc4 --output Build/packages` to reproduce the release build locally. Replace the example version with the one you need. The script uses the .NET 10 SDK, official NuGet references and a checksum-verified BigBrain 2.0.0 download. It builds both targets without an installed game. The usual local SPT 5 build still uses your installed DLLs.

Use **Actions > Release > Run workflow** on `dev` for a build check. This checks both ZIPs without creating a tag or release. Pushing a version tag from a commit containing this workflow creates one draft with both ZIPs attached. A tag such as `v5.0.0-rc4` marks the draft as a prerelease. Review the notes and attachments before publishing.

## Credits

Solarint created SAIN. Arch maintained the project and integrated the first 5.0 changes. Fums ported SAIN to SPT 5 and tested the IL2CPP implementation. See the [original port notes](SPT5-PORT-CHANGES.md), [earlier README](README-4.1.md) and [third-party notices](THIRD_PARTY_NOTICES.md).

The following sections are from Solarint's original project description. You can support Solarint on [Patreon](https://www.patreon.com/c/Solarint).

## SAIN's History
SAIN is a first for many things for me. 
I had 0 experience in coding or managing a project of this size when I started SAIN. 
It originally started as a simple patch in Tarkov's code to manually swap the firerate on Bot Weapons to Semi-auto for enemies past 50 meters.
I kept adding nuance and new features one by one until it grew into the slightly convoluted and overdesigned beast it is today!
Because making SAIN was how I learned C# and coding in general, the quality of code can vary wildly, but I've replaced *most* of the ancient code by now.
There are many classes that I created essentially just to see if I could, and I used them as learning experiences. 
SAIN is very jank, in the classic style of some of my favorite games like S.T.A.L.K.E.R. and ARMA.
It's also "Dynamic" in the sense that it is about 95% map/level agnostic, as long as the level has NavMesh to querry. 
It should work perfectly with any future level or location revamp released in the game.

## SAIN Design Principles
SAIN primary focus is to make challenging but fair bots by immitating player tactics in Tactical Shooters. 
It is designed in such a way that all bots are subject to strict limitations, and make decisions based upon what a player might reasonably be able to see/hear. 
With the exception of minor features that prioritize optimization and performance, bot behavior does not cheat nor receive any information on their enemy that couldn't reasonably be communicated between two players. 
With that limitation, bots can perform a large variety of decisions that players tend to do in player vs player fight. Many of these are inspired by my own experience playing tactical shooters for over a decade. 
SAIN is also built with user customization in mind. As an individual with limited resources, there are several features within SAIN that are set up with the intention that power users can tweak and share "Presets" - essentially mods for SAIN.
Most internal configuration for AI can be changed (writing documentation for all these is tedious work), and changes made within the GUI take effect right away to see the differences live.
