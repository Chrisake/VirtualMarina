using System.Numerics;
using VirtualMarina.Core.Api;
using VirtualMarina.Core.Design;
using VirtualMarina.Core.Domain;
using VirtualMarina.Designer.Resources;
using static VirtualMarina.Designer.PropertyFields;

namespace VirtualMarina.Designer;

/// <summary>The pier properties dialog, shared by both apps: what it shows of a pier, and the pier that what was typed asks for.</summary>
public static class PierPropertiesPlanner
{
    /// <summary>Longer than any pier there is, so a slip of the finger is caught.</summary>
    private const float LongestPier = 5000f;

    /// <summary>The fields, in the order the dialog shows them.</summary>
    private enum Field
    {
        Id,
        Name,
        Length,
        Width,
        Heading,
        DeckHeight,
        StartX,
        StartZ,
        Construction,
        Sides,
        Services,
    }

    /// <summary>The dialog for a pier.</summary>
    /// <param name="pier">The pier.</param>
    /// <param name="typed">What was typed before a refusal, or null to show the pier as it is.</param>
    public static DesignerPrompt Prompt(Pier pier, IReadOnlyList<string>? typed = null)
    {
        ArgumentNullException.ThrowIfNull(pier);
        return new DesignerPrompt(Strings.Format(Strings.PierPropertiesTitle, pier.Id), Holding(Fields(pier), typed));
    }

    /// <summary>Reads the dialog back: the pier it asks for, or why it cannot be had.</summary>
    /// <param name="designer">The designer, which knows which ids are taken.</param>
    /// <param name="pier">The pier the dialog was opened on.</param>
    /// <param name="values">The fields' values, in the order <see cref="Prompt"/> gave them.</param>
    /// <returns>The changed pier, equal to <paramref name="pier"/> when nothing changed; or null and the message to show.</returns>
    public static (Pier? Pier, string? Problem) Read(MarinaDesigner designer, Pier pier, IReadOnlyList<string> values)
    {
        ArgumentNullException.ThrowIfNull(designer);
        ArgumentNullException.ThrowIfNull(pier);
        ArgumentNullException.ThrowIfNull(values);
        var form = new PropertyForm<Field>(Fields(pier), values);

        var id = form.Text(Field.Id);
        if (id.Length == 0) return (null, Strings.PierIdEmpty);
        if (!designer.IsPierIdAvailable(id, pier.Id)) return (null, Strings.Format(Strings.RenameTakenBody, id));

        var name = form.Text(Field.Name);
        var changed = pier with
        {
            Id = id,
            Name = name.Length == 0 ? id : name,
            Length = form.Number(Field.Length, pier.Length, new DesignerSettingRange(MarinaDesigner.MinimumPierLength, LongestPier, pier.Length)),
            Width = form.Number(Field.Width, pier.Width, DesignerLimits.PierWidth),
            HeadingDegrees = form.Number(Field.Heading, pier.HeadingDegrees),
            Start = new Vector2(form.Number(Field.StartX, pier.Start.X), form.Number(Field.StartZ, pier.Start.Y)),
            Type = form.Choice(Field.Construction, pier.Type),
            BerthingSides = form.Choice(Field.Sides, pier.BerthingSides),
            Services = form.Choice(Field.Services, pier.Services),
        };

        // Set only when typed: a height left alone goes on following the construction.
        var deck = form.Number(Field.DeckHeight, pier.DeckHeight, new DesignerSettingRange(0f, 5f, pier.DeckHeight));
        if (deck != pier.DeckHeight) changed = changed with { DeckHeight = deck };
        return form.Problem is { } problem ? (null, problem) : (changed, null);
    }

    private static List<DesignerPromptField> Fields(Pier pier) =>
    [
        Half(Strings.BerthFieldId, pier.Id, Strings.PierFieldIdHint),
        Half(Strings.BerthFieldName, pier.Name),
        Half(Strings.BerthLength, Show(pier.Length), Strings.PierFieldLengthHint),
        Half(Strings.BerthWidth, Show(pier.Width)),
        Half(Strings.PierFieldHeading, Show(pier.HeadingDegrees), Strings.BerthFieldHeadingHint),
        Half(Strings.PierFieldDeck, Show(pier.DeckHeight), Strings.PierFieldDeckHint),
        Half(Strings.PierFieldStartX, Show(pier.Start.X), Strings.BerthFieldCenterXHint),
        Half(Strings.PierFieldStartZ, Show(pier.Start.Y), Strings.BerthFieldCenterZHint),
        Choice(Strings.PierConstruction, pier.Type, DesignerChoices.PierTypes),
        Choice(Strings.PierBerths, pier.BerthingSides, DesignerChoices.BerthingSides),
        Choice(Strings.BerthFieldServices, pier.Services, DesignerChoices.Services),
    ];
}
