using System.Text.RegularExpressions;
using VirtualMarina.Designer.Resources;

namespace VirtualMarina.Designer;

/// <summary>A group of keys in Help ▸ Shortcuts.</summary>
/// <param name="Title">Its heading.</param>
/// <param name="Note">When its keys apply, or null.</param>
/// <param name="Rows">Its keys, in order.</param>
public sealed record ShortcutSection(string Title, string? Note, IReadOnlyList<ShortcutRow> Rows);

/// <summary>One line of Help ▸ Shortcuts.</summary>
/// <param name="Keys">The keys or mouse actions that do it, each on its own: "Ctrl+Y" and "Ctrl+Shift+Z".</param>
/// <param name="Description">What they do.</param>
public sealed record ShortcutRow(IReadOnlyList<string> Keys, string Description);

/// <summary>
/// What Help ▸ Shortcuts lists. The mouse, camera and drawing keys are written out in the resources; the menu
/// commands and the tool letters are listed from <see cref="DesignerCommands"/>, so the help cannot fall behind them.
/// </summary>
public static partial class ShortcutHelp
{
    /// <summary>The whole help for a platform.</summary>
    /// <param name="platform">Desktop or browser, which differ in a few keys.</param>
    public static IReadOnlyList<ShortcutSection> Sections(DesignerPlatform platform) =>
    [
        .. Read(Strings.ShortcutsMouse),
        .. Read(Strings.ShortcutsCamera),
        .. Read(Strings.ShortcutsDrawing),
        Section(Strings.ShortcutsTools, Rows(platform, command => command.ViewOnly)),
        Section(Strings.ShortcutsCommands, Rows(platform, command => !command.ViewOnly && command.Id != DesignerCommandId.Escape)),
    ];

    private static List<ShortcutRow> Rows(DesignerPlatform platform, Func<DesignerCommand, bool> include) =>
        DesignerCommands.All
            .Where(command => include(command) && command.Gestures(platform).Count > 0)
            .Select(command => new ShortcutRow(
                command.Gestures(platform).Select(gesture => gesture.DisplayText).ToList(),
                command.PlainLabel.TrimEnd('…', '.')))
            .ToList();

    /// <summary>Reads sections written out in the resources: a heading, then an indented line for each key.</summary>
    private static List<ShortcutSection> Read(string text)
    {
        var sections = new List<ShortcutSection>();
        var rows = new List<ShortcutRow>();
        foreach (var line in text.Split('\n').Select(line => line.TrimEnd()).Where(line => line.Length > 0))
        {
            if (RowPattern().Match(line) is { Success: true } row)
            {
                rows.Add(new ShortcutRow(row.Groups["keys"].Value.Split(',', StringSplitOptions.TrimEntries), row.Groups["text"].Value));
            }
            else
            {
                rows = [];
                sections.Add(Section(line, rows));
            }
        }

        return sections;
    }

    /// <summary>A section whose heading may end in a note in parentheses.</summary>
    private static ShortcutSection Section(string heading, IReadOnlyList<ShortcutRow> rows)
    {
        var note = heading.IndexOf(" (", StringComparison.Ordinal);
        return note < 0 || !heading.EndsWith(')')
            ? new ShortcutSection(heading, null, rows)
            : new ShortcutSection(heading[..note], heading[(note + 2)..^1], rows);
    }

    /// <summary>The last gap of two or more spaces parts the keys from the description; "+  -" has one of its own.</summary>
    [GeneratedRegex(@"^\s{2,}(?<keys>\S.*?)\s{2,}(?<text>\S+(?: \S+)*)$", RegexOptions.CultureInvariant)]
    private static partial Regex RowPattern();
}
