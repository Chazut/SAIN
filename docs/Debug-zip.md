# Sending us a debug zip

SAIN saves a small zip after every raid with what the bots did in it. If a bot felt wrong, send that zip along with your report.

1. Finish the raid (or die, or extract) and wait until you're back in the menu.
2. Open the SAIN web page (F6 in game, or Mod Pages in the launcher) and go to **Debug report**.
3. Download the raid you mean and attach it to your report on Discord or GitHub. Say which bot it was and roughly when. "The scav at the crossroads, 10 minutes in" is enough.

It works the same with a Fika headless or when a friend hosts. The zips are on the server everybody plays on.

If the game couldn't reach the server after the raid, the zip is in `BepInEx/SAIN/Debug` on the PC that ran the bots.

## What's in it

| File | What it has |
| --- | --- |
| `report.txt` | Map, time, who hosted the raid (SPT profile name), SAIN and SPT version, preset, frame rate, client mods, and every fight with a player |
| `fights.csv` | Every fight SAIN's bots had: bot type, distance, how long it took to see and to shoot, shots, hits, how it ended |
| `settings.json` | The preset's numbers for the bots in that raid |

The only name in it is the SPT profile name of whoever hosted. Nothing from the PC: no Windows or PC name, no folders, no ids, no chat. Players in the fights are only called "player" and bots get a number. The name of a custom preset is left out too. You can open the zip and read all of it.

## What it costs

During the raid SAIN writes down a line when a bot sees, shoots, hits or kills somebody, and counts the frames. The zip is made and sent in the background once the raid is over.

The server keeps the last 5 zips and never more than 5 MB. You can turn it off on the same page.
