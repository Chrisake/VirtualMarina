using VirtualMarina.Core.Design;
using VirtualMarina.Core.Domain;
using VirtualMarina.Core.Mathematics;
using VirtualMarina.Designer.Resources;
using static VirtualMarina.Designer.PropertyFields;

namespace VirtualMarina.Designer;

/// <summary>
/// The land area properties dialog, shared by both apps: what it shows of a land area, and the one that what was typed asks
/// for. Its corners are not here: they are dragged in the view.
/// </summary>
public static class LandPropertiesPlanner
{
    /// <summary>The fields, in the order the dialog shows them.</summary>
    private enum Field
    {
        Id,
        Name,
        Surface,
        Height,
        Area,
    }

    /// <summary>The dialog for a land area.</summary>
    /// <param name="land">The land area.</param>
    /// <param name="typed">What was typed before a refusal, or null to show the land area as it is.</param>
    public static DesignerPrompt Prompt(LandArea land, IReadOnlyList<string>? typed = null)
    {
        ArgumentNullException.ThrowIfNull(land);
        return new DesignerPrompt(Strings.Format(Strings.LandPropertiesTitle, land.DisplayName), Holding(Fields(land), typed));
    }

    /// <summary>Reads the dialog back: the land area it asks for, or why it cannot be had.</summary>
    /// <param name="land">The land area the dialog was opened on.</param>
    /// <param name="values">The fields' values, in the order <see cref="Prompt"/> gave them.</param>
    /// <returns>The changed land area, equal to <paramref name="land"/> when nothing changed; or null and the message to show.</returns>
    public static (LandArea? Land, string? Problem) Read(LandArea land, IReadOnlyList<string> values)
    {
        ArgumentNullException.ThrowIfNull(land);
        ArgumentNullException.ThrowIfNull(values);
        var form = new PropertyForm<Field>(Fields(land), values);
        var name = form.Text(Field.Name);
        var changed = land with
        {
            Name = name.Length > 0 ? name : string.IsNullOrEmpty(land.Name) ? land.Name : null,
            Kind = form.Choice(Field.Surface, land.Kind),
            Height = form.Number(Field.Height, land.Height, DesignerLimits.LandHeight),
        };
        return form.Problem is { } problem ? (null, problem) : (changed, null);
    }

    private static List<DesignerPromptField> Fields(LandArea land) =>
    [
        Half(Strings.BerthFieldId, land.Id) with { IsReadOnly = true },
        Half(Strings.BerthFieldName, land.Name ?? string.Empty, Strings.BerthFieldNameHint),
        Choice(Strings.LandSurface, land.Kind, DesignerChoices.LandKinds),
        Half(Strings.LandHeight, Show(land.Height), Strings.LandHeightTip),
        Half(Strings.LandFieldArea, Show(MathF.Round(MathF.Abs(PolygonMath.SignedArea(land.Points))))) with { IsReadOnly = true },
    ];
}
