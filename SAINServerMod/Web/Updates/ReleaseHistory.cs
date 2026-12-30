namespace SAINServerMod.Web.Updates;

public static class ReleaseHistory
{
    /// <summary>
    /// The releases for the running SPT version, plus everything back to the last full release whatever it was made for.
    /// Release candidates don't repeat each other's notes, so leaving one out hides part of what changed.
    /// </summary>
    public static List<GitHubRelease> SinceLastFullRelease(IEnumerable<GitHubRelease> releases, Func<GitHubRelease, bool> isCompatible)
    {
        List<GitHubRelease> published = [.. releases.Where(release => !release.Draft).OrderByDescending(release => release.PublishedAt)];
        int lastFull = published.FindIndex(release => !release.Prerelease);

        return [.. published.Where((release, index) => index <= lastFull || isCompatible(release))];
    }

    /// <summary>
    /// Puts notes that aren't on GitHub yet on top: the tag on the first line, the title on the second, the notes after that.
    /// They go away once a release with that tag is out.
    /// </summary>
    public static List<GitHubRelease> WithUnreleased(List<GitHubRelease> releases, string text)
    {
        string[] parts = text.Replace("\r\n", "\n").Split('\n', 3);
        if (parts.Length < 3 || releases.Any(release => string.Equals(release.TagName, parts[0].Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            return releases;
        }

        return
        [
            new GitHubRelease
            {
                TagName = parts[0].Trim(),
                Name = parts[1].Trim(),
                Body = parts[2],
                Prerelease = true,
            },
            .. releases,
        ];
    }
}
