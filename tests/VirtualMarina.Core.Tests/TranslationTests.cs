using System.Text.RegularExpressions;
using System.Xml.Linq;
using VirtualMarina.Core.Geometry;
using VirtualMarina.TestSupport;

namespace VirtualMarina.Core.Tests;

/// <summary>
/// Every Strings.resx of the repository has a complete Greek Strings.el.resx beside it. Read from the files rather than
/// from the assemblies, so this one test project covers the libraries, the apps and the samples alike.
/// </summary>
public partial class TranslationTests
{
    /// <summary>Keys whose text is the same in both languages: names, units and bare placeholders.</summary>
    private static readonly HashSet<string> SameInGreek = new(StringComparer.Ordinal)
    {
        "TooltipSize", "TooltipBerthAndBoat", "OverlayMeters", "TreeDensity",
        "AppName", "WindowTitle", "UnsavedMarker", "StatusPointer", "LogEntry", "LogFailed", "WarnBody", "DialogOk",
        "ResetGlyph", "CameraGoToGlyph", "CameraDeleteGlyph", "Percent", "ValueMetersWhole", "ValueMeters", "ValueTimes",
        "BerthFieldId", "AboutCopyright",
    };

    public static TheoryData<string> Projects()
    {
        var data = new TheoryData<string>();
        foreach (var file in new[] { "src", "apps", "samples" }
            .SelectMany(folder => Directory.EnumerateFiles(Path.Combine(RepositoryRoot.Path, folder), "Strings.resx", SearchOption.AllDirectories))
            .Where(file => !IsBuildOutput(file))
            .Order(StringComparer.Ordinal))
        {
            data.Add(Path.GetRelativePath(RepositoryRoot.Path, Path.GetDirectoryName(file)!).Replace('\\', '/'));
        }

        return data;
    }

    [Fact]
    public void EveryProjectWithText_IsCovered() => Assert.Equal(8, Projects().Count);

    [Theory]
    [MemberData(nameof(Projects))]
    public void Greek_HasTheSameKeysAsEnglish(string folder)
    {
        var english = Read(folder, "Strings.resx");
        var greek = Read(folder, "Strings.el.resx");

        Assert.Empty(english.Keys.Except(greek.Keys));
        Assert.Empty(greek.Keys.Except(english.Keys));
    }

    [Theory]
    [MemberData(nameof(Projects))]
    public void Greek_IsThereForEveryText(string folder)
    {
        var english = Read(folder, "Strings.resx");
        var greek = Read(folder, "Strings.el.resx");

        Assert.Empty(greek.Where(entry => string.IsNullOrWhiteSpace(entry.Value)).Select(entry => entry.Key));

        // A text left in English, or copied and forgotten.
        Assert.Empty(greek.Where(entry => entry.Value == english[entry.Key] && !SameInGreek.Contains(entry.Key)).Select(entry => entry.Key));
    }

    [Theory]
    [MemberData(nameof(Projects))]
    public void Greek_HasTheSamePlaceholders(string folder)
    {
        var english = Read(folder, "Strings.resx");
        var greek = Read(folder, "Strings.el.resx");

        Assert.All(english, entry => Assert.Equal(Placeholders(entry.Value), Placeholders(greek[entry.Key])));
    }

    [Theory]
    [MemberData(nameof(Projects))]
    public void Greek_HasAnAccessKeyWhereverEnglishHasOne(string folder)
    {
        var english = Read(folder, "Strings.resx");
        var greek = Read(folder, "Strings.el.resx");

        Assert.All(english, entry => Assert.Equal(HasAccessKey(entry.Value), HasAccessKey(greek[entry.Key])));
    }

    [Theory]
    [MemberData(nameof(Projects))]
    public void EveryKeyTheCodeAsksFor_IsInTheResourceFile_AndTheOtherWayRound(string folder)
    {
        var code = File.ReadAllText(Path.Combine(RepositoryRoot.Path, folder, "Strings.cs"));
        var asked = KeyInCode().Matches(code).Select(match => match.Groups[1].Value).ToHashSet(StringComparer.Ordinal);
        var english = Read(folder, "Strings.resx");

        Assert.Empty(asked.Except(english.Keys));
        Assert.Empty(english.Keys.Except(asked));
    }

    /// <summary>The overlay is drawn in the built-in lettering, which shows a question mark for what it has no strokes for.</summary>
    [Theory]
    [InlineData("Strings.resx")]
    [InlineData("Strings.el.resx")]
    public void TextDrawnInTheScene_HasAGlyphForEveryCharacter(string file)
    {
        var drawn = Read("src/VirtualMarina.Core/Resources", file)
            .Where(entry => entry.Key.StartsWith("Overlay", StringComparison.Ordinal) || entry.Key.StartsWith("UndoPlaceDividers", StringComparison.Ordinal) || entry.Key.StartsWith("UndoRemoveDividers", StringComparison.Ordinal))
            .ToArray();
        Assert.NotEmpty(drawn);

        Assert.True(GlyphFont.TryGetMeshId('?', out var missing));
        Assert.All(drawn, entry =>
        {
            foreach (var character in Placeholder().Replace(entry.Value, "0").Where(c => c != '?' && !char.IsWhiteSpace(c)))
            {
                Assert.True(GlyphFont.TryGetMeshId(character, out var id));
                Assert.True(id != missing, $"{entry.Key}: no glyph for '{character}'");
            }
        });
    }

    private static Dictionary<string, string> Read(string folder, string file) =>
        XDocument.Load(Path.Combine(RepositoryRoot.Path, folder, file), LoadOptions.PreserveWhitespace)
            .Root!.Elements("data")
            .ToDictionary(data => data.Attribute("name")!.Value, data => data.Element("value")!.Value, StringComparer.Ordinal);

    /// <summary>The placeholders of a text with their formats, in order of number: a translation may move them about.</summary>
    private static string Placeholders(string text) =>
        string.Join(' ', Placeholder().Matches(text).Select(match => match.Value).Order(StringComparer.Ordinal));

    private static bool HasAccessKey(string text) => text.Replace("&&", string.Empty, StringComparison.Ordinal).Contains('&', StringComparison.Ordinal);

    private static bool IsBuildOutput(string file) =>
        file.Split(["/", "\\"], StringSplitOptions.None).Any(part => part is "bin" or "obj");

    [GeneratedRegex(@"\{[^{}]+\}")]
    private static partial Regex Placeholder();

    [GeneratedRegex("Get\\(\"([^\"]+)\"\\)")]
    private static partial Regex KeyInCode();
}
