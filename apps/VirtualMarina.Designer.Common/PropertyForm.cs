using System.Globalization;
using VirtualMarina.Core.Design;
using VirtualMarina.Designer.Resources;

namespace VirtualMarina.Designer;

/// <summary>
/// What was typed into a properties dialog, read field by field, keeping the first thing wrong with it. The berth, pier and
/// land area dialogs all read theirs with this.
/// </summary>
/// <typeparam name="TField">The dialog's fields, numbered from 0 in the order it shows them.</typeparam>
/// <param name="shown">The fields as the dialog first showed them.</param>
/// <param name="values">What they hold now.</param>
internal sealed class PropertyForm<TField>(IReadOnlyList<DesignerPromptField> shown, IReadOnlyList<string> values)
    where TField : struct, Enum
{
    /// <summary>The first thing wrong, as the user is told it; null while nothing is.</summary>
    public string? Problem { get; private set; }

    /// <summary>What a field holds, trimmed.</summary>
    public string Text(TField field) => Index(field) < values.Count ? values[Index(field)].Trim() : shown[Index(field)].Value;

    /// <summary>The choice made in a drop-down, or what it was when it holds none of the enum's values.</summary>
    public T Choice<T>(TField field, T current) where T : struct, Enum => Enum.TryParse<T>(Text(field), out var chosen) ? chosen : current;

    /// <summary>The number in a field. One left as it was shown stays exactly what it was, rounding and limits aside.</summary>
    public float Number(TField field, float current, DesignerSettingRange? limits = null)
    {
        var text = Text(field);
        var before = shown[Index(field)];
        if (string.Equals(text, before.Value, StringComparison.Ordinal)) return current;

        // Either decimal mark will do, whatever the computer's own is.
        if (!float.TryParse(text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var number) || !float.IsFinite(number))
        {
            Problem ??= Strings.Format(Strings.BerthNumberInvalid, before.Label);
            return current;
        }

        if (limits is { } range && !range.Contains(number))
        {
            Problem ??= Strings.Format(Strings.BerthNumberRange, before.Label, PropertyFields.Show(range.Minimum), PropertyFields.Show(range.Maximum));
            return current;
        }

        return number;
    }

    private static int Index(TField field) => Convert.ToInt32(field, CultureInfo.InvariantCulture);
}

/// <summary>The fields the properties dialogs are made of.</summary>
internal static class PropertyFields
{
    /// <summary>A short field, which shares its line with the next.</summary>
    public static DesignerPromptField Half(string label, string value, string? hint = null) => new(label, value, hint) { IsHalf = true };

    /// <summary>A drop-down of an enum's values.</summary>
    public static DesignerPromptField Choice<T>(string label, T value, IEnumerable<T> offered) where T : struct, Enum => new(label, value.ToString())
    {
        // What it is now is always among them, so that opening the dialog and accepting it changes nothing.
        Choices = offered.Union([value]).Select(choice => new DesignerPromptChoice(choice.ToString(), DesignerChoices.Describe(choice))).ToArray(),
    };

    /// <summary>A number to the centimetre, with the user's own decimal mark.</summary>
    public static string Show(float value) => value.ToString("0.##", CultureInfo.CurrentCulture);

    /// <summary>The fields holding what was typed before a refusal; as they are when nothing was.</summary>
    public static IReadOnlyList<DesignerPromptField> Holding(IReadOnlyList<DesignerPromptField> fields, IReadOnlyList<string>? typed) =>
        typed is null ? fields : fields.Select((field, index) => index < typed.Count ? field with { Value = typed[index] } : field).ToArray();
}
