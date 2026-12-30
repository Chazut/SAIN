namespace SAINServerMod.Web.Updates;

public enum ReleaseBlockKind
{
    Text,
    Heading,
    List,
    NumberedList,
    Table,
}

/// <summary>One piece of a release body. A table keeps its cells in <see cref="Rows"/>, everything else its text in <see cref="Lines"/>.</summary>
public sealed record ReleaseBlock(ReleaseBlockKind Kind)
{
    public List<string> Lines { get; } = [];
    public List<string[]> Rows { get; } = [];
}

public static class ReleaseNotesParser
{
    public static List<ReleaseBlock> Parse(string? body)
    {
        List<ReleaseBlock> blocks = [];

        if (string.IsNullOrWhiteSpace(body))
        {
            return blocks;
        }

        ReleaseBlock? current = null;

        foreach (string rawLine in body.Replace("\r\n", "\n").Split('\n'))
        {
            string line = rawLine.Trim();

            // A blank line or a rule ends whatever came before it.
            if (line.Length == 0 || IsRule(line))
            {
                current = null;
                continue;
            }

            (ReleaseBlockKind kind, string text) = Read(line);

            if (current is null || current.Kind != kind || kind == ReleaseBlockKind.Heading)
            {
                current = new ReleaseBlock(kind);
                blocks.Add(current);
            }

            if (kind != ReleaseBlockKind.Table)
            {
                current.Lines.Add(text);
            }
            else if (!IsTableDivider(line))
            {
                current.Rows.Add(line.Trim('|').Split('|', StringSplitOptions.TrimEntries));
            }
        }

        return blocks;
    }

    private static (ReleaseBlockKind Kind, string Text) Read(string line)
    {
        if (line.StartsWith('#'))
        {
            return (ReleaseBlockKind.Heading, line.TrimStart('#').Trim());
        }

        if (line.StartsWith("- ") || line.StartsWith("* ") || line.StartsWith("+ "))
        {
            return (ReleaseBlockKind.List, line[2..].Trim());
        }

        if (line.StartsWith('|') && line.Length > 1)
        {
            return (ReleaseBlockKind.Table, line);
        }

        int digits = line.TakeWhile(char.IsAsciiDigit).Count();

        if (digits is > 0 and < 3 && line[digits..].StartsWith(". "))
        {
            return (ReleaseBlockKind.NumberedList, line[(digits + 2)..].Trim());
        }

        return (ReleaseBlockKind.Text, line);
    }

    private static bool IsRule(string line)
    {
        return line.Length >= 3 && (line.All(c => c == '-') || line.All(c => c == '*') || line.All(c => c == '_'));
    }

    private static bool IsTableDivider(string line)
    {
        return line.Contains('-') && line.All(c => c is '|' or '-' or ':' or ' ');
    }
}
