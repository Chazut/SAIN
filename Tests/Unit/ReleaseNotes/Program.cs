using SAINServerMod.Web.Updates;

void Check(bool ok, string what)
{
    if (!ok)
    {
        throw new InvalidOperationException(what);
    }
}

GitHubRelease Release(string tag, int day, bool pre, bool draft = false) =>
    new()
    {
        TagName = tag,
        Prerelease = pre,
        Draft = draft,
        PublishedAt = new DateTimeOffset(2026, 12, day, 0, 0, 0, TimeSpan.Zero),
    };

string Tags(List<GitHubRelease> releases) => string.Join(' ', releases.Select(release => release.TagName));

// On SPT 5.0 only rc4 is marked as compatible. The candidates before it and the last full release still have to show.
GitHubRelease[] feed =
[
    Release("rc5-draft", 28, true, draft: true),
    Release("rc4", 27, true),
    Release("rc3", 22, true),
    Release("rc2", 19, true),
    Release("rc1", 16, true),
    Release("4.5.1", 4, false),
    Release("4.5.0", 3, false),
    Release("old-for-5.0", 2, false),
];
bool Compatible(GitHubRelease release) => release.TagName is "rc4" or "old-for-5.0";

Check(Tags(ReleaseHistory.SinceLastFullRelease(feed, Compatible)) == "rc4 rc3 rc2 rc1 4.5.1 old-for-5.0", "history back to the last full release");
Check(Tags(ReleaseHistory.SinceLastFullRelease(feed.Reverse(), Compatible)) == "rc4 rc3 rc2 rc1 4.5.1 old-for-5.0", "newest first");
Check(Tags(ReleaseHistory.SinceLastFullRelease(feed.Where(r => r.Prerelease), Compatible)) == "rc4", "no full release in the feed");
Check(ReleaseHistory.SinceLastFullRelease([], Compatible).Count == 0, "empty feed");

const string UNRELEASED = "rc5\r\nRC5, not out yet\r\n- one\r\n- two";
List<GitHubRelease> withNext = ReleaseHistory.WithUnreleased([.. feed], UNRELEASED);
Check(withNext[0] is { TagName: "rc5", Name: "RC5, not out yet", Body: "- one\n- two", PublishedAt: null } && withNext.Count == feed.Length + 1, "unreleased notes on top");
Check(ReleaseHistory.WithUnreleased([Release("rc5", 30, true)], UNRELEASED).Count == 1, "gone once it's out");
Check(ReleaseHistory.WithUnreleased([], "rc5").Count == 0, "no notes in the file");

string body = string.Join(
    "\r\n",
    "# Title",
    "Two lines",
    "of text",
    "- one",
    "- two",
    "",
    "| Setting | Groups |",
    "| --- | ---: |",
    "| A | b |",
    "| C | d |",
    "",
    "1. First",
    "2. Second",
    "---",
    "## Last"
);
List<ReleaseBlock> blocks = ReleaseNotesParser.Parse(body);
Check(
    string.Join(' ', blocks.Select(block => block.Kind)) == "Heading Text List Table NumberedList Heading",
    "kinds: " + string.Join(' ', blocks.Select(block => block.Kind))
);
Check(blocks[1].Lines.Count == 2 && blocks[2].Lines.SequenceEqual(["one", "two"]), "text and list");
Check(blocks[3].Rows.Count == 3 && blocks[3].Rows[1].SequenceEqual(["A", "b"]), "table without its divider");
Check(blocks[4].Lines.SequenceEqual(["First", "Second"]), "numbered list");
Check(ReleaseNotesParser.Parse("5.0 is out")[0].Kind == ReleaseBlockKind.Text, "a version number is no list");

// Long notes used to stop after 12 blocks.
Check(ReleaseNotesParser.Parse(string.Join("\n\n", Enumerable.Range(0, 60).Select(i => "## " + i))).Count == 60, "long notes stay whole");
Check(ReleaseNotesParser.Parse(null).Count == 0, "no body");

Console.WriteLine("Release notes: passed.");
