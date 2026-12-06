namespace SAINServerMod.Web.Updates;

/// <summary>
/// SPT 5.0 port: patch notes for the port's own versions. They ship inside the mod, so the Updates page shows them
/// offline too, above the upstream GitHub feed (which only has the 4.x releases).
/// </summary>
public static class LocalReleaseNotes
{
    public static readonly IReadOnlyList<GitHubRelease> All =
    [
        new GitHubRelease
        {
            TagName = "v5.0.0",
            Name = "v5.0.0",
            PublishedAt = new DateTimeOffset(2026, 12, 5, 0, 0, 0, TimeSpan.Zero),
            Prerelease = false,
            Body = """
                <!-- compat: SPT 5.0 -->

                # This release is for SPT 5.0

                ## SAIN 5.0.0

                - Updated to SPT 5.0
                - Added presets for the new bot types (Sentries, Black Division, RUAF, Wedge, Scourge and the Free Rogues)
                - Black Division, RUAF, Wedge and Scourge now fight with SAIN (Vanilla Black Division, Vanilla RUAF and Vanilla Wedge keep them vanilla)
                - Bots now hold a movement decision for at least 1.5 seconds instead of flipping every tick (Decision Hold Seconds, 0 turns it off)
                - Bots now step sideways when a squadmate blocks their shot (Sidestep When A Friend Blocks)
                - Fixed bots spinning on the spot while reloading or out of ammo
                - Fixed bots turning back and forth at the edge of a grenade's range
                - Fixed doors opened without a player throwing an error and staying shut
                - Fixed bots in combat being pulled back down stairs over and over instead of fighting
                - Fixed bots switching between their guns every few seconds when they had nothing to reload
                - The F6 in-game editor is back
                - Wedge on Labs and the seasonal Black Division raiders now share the Wedge and Black Division Raider settings, so each shows once in the editor
                - The web editor now hides bot setting categories with nothing to show, as the F6 editor does
                - Black Division, RUAF, Wedge and Scourge now use a close voice line when their voice has no line for a squad call, so their squads stay vocal
                - Added Talkative Black Division (on), so Black Division chat when at peace like Raiders and Rogues
                """,
        },
    ];
}
