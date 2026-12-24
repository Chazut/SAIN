# SAIN for SPT 5

This development branch combines Fums' SPT 5 port with SAIN 5.0.0 RC3, including Combat Tactics from COMET. It also includes the [active preset API](docs/Active-preset.md) and controls for suppressive fire into bushes. Use a separate working directory for older SPT versions.

## Install

1. Start SPT 5 once so BepInEx generates its IL2CPP interop assemblies. Install BigBrain 2.0.0 or a compatible later version.
2. Close the game and server. Back up your settings and remove standalone COMET from both the plugins and server mods directories.
3. Copy the contents of `Build/` into your SPT 5 folder. Keep the client and server on the same build.
4. Start the server and game. Press **F6** to open the server's preset editor in a browser. Select **Combat tactics** to change the difficulty or choose **Off** to use SAIN without COMET tactics.

[Combat Tactics settings](docs/Tactical-presets.md) cover opponent filters and scope. With **Limit AI vs AI** enabled, distant bots can fight without using the extra tactical decisions.

## Build and test

Use the .NET 10 SDK, PowerShell 7 and Python 3. Set the environment variable `SPTPath` to the game directory or create a local `spt-path.txt` containing that path. The client references the installed game, BepInEx and BigBrain. The server references the assemblies in `SPT_Runtime`.

```powershell
$env:SPTPath = 'D:\Games\SPT5'
dotnet build SAIN.slnx -c Release
./Tests/Verify.ps1
./Tests/Integration/PackagedEditor/Verify.ps1
```

The package goes into `Build/`. The packaged editor test accepts `-FikaCore` for an optional Fika fixture. Test the actual client in a DEV raid before distributing builds. The hosted release workflow requires access to the SPT 5 reference assemblies.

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
