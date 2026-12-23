using System.Globalization;
using VirtualMarina.Core.Api;
using VirtualMarina.Core.Design;
using VirtualMarina.Core.Domain;
using VirtualMarina.Designer.Resources;

namespace VirtualMarina.Designer;

/// <summary>
/// The berth properties dialog, shared by both apps: what it shows of a berth, and the berth that what was typed asks
/// for. Status, boat and flags are left out: they belong to the application running the marina, and a design is saved
/// without them.
/// </summary>
public static class BerthPropertiesPlanner
{
    private const string Yes = "yes";
    private const string No = "no";

    /// <summary>The fields, in the order the dialog shows them. The last two are for a berth on a pier only.</summary>
    private enum Field
    {
        Id,
        Name,
        Place,
        Length,
        Width,
        Draft,
        Heading,
        CenterX,
        CenterZ,
        Services,
        Fingers,
    }

    /// <summary>The dialog for a berth.</summary>
    /// <param name="marina">The marina, for what the berth's pier or land area is called.</param>
    /// <param name="berth">The berth.</param>
    /// <param name="typed">What was typed before a refusal, or null to show the berth as it is.</param>
    public static DesignerPrompt Prompt(IMarinaVisualizer marina, Berth berth, IReadOnlyList<string>? typed = null)
    {
        ArgumentNullException.ThrowIfNull(marina);
        ArgumentNullException.ThrowIfNull(berth);
        var fields = Fields(marina, berth);
        if (typed is not null) fields = fields.Select((field, index) => index < typed.Count ? field with { Value = typed[index] } : field).ToList();
        return new DesignerPrompt(Strings.Format(Strings.BerthPropertiesTitle, berth.Id), fields);
    }

    /// <summary>Reads the dialog back: the berth it asks for, or why it cannot be had.</summary>
    /// <param name="marina">The marina, whose designer knows which names are taken.</param>
    /// <param name="berth">The berth the dialog was opened on.</param>
    /// <param name="values">The fields' values, in the order <see cref="Prompt"/> gave them.</param>
    /// <returns>The changed berth, equal to <paramref name="berth"/> when nothing changed; or null and the message to show.</returns>
    public static (Berth? Berth, string? Problem) Read(MarinaVisualizer marina, Berth berth, IReadOnlyList<string> values)
    {
        ArgumentNullException.ThrowIfNull(marina);
        ArgumentNullException.ThrowIfNull(berth);
        ArgumentNullException.ThrowIfNull(values);
        var form = new Form(Fields(marina, berth), values);

        var id = form.Text(Field.Id);
        if (id.Length == 0) return (null, Strings.BerthIdEmpty);
        if (!marina.Designer.IsBerthNameAvailable(id, berth.Id)) return (null, Strings.Format(Strings.RenameTakenBody, id));

        var length = form.Number(Field.Length, berth.Length, DesignerLimits.BerthLength);
        var width = form.Number(Field.Width, berth.Width, DesignerLimits.BerthWidth);
        var draft = form.Text(Field.Draft).Length == 0 ? null : (float?)form.Number(Field.Draft, berth.MaxDraft ?? 0f, DesignerLimits.BerthDepth);
        var heading = form.Number(Field.Heading, berth.HeadingDegrees);
        var center = new System.Numerics.Vector2(form.Number(Field.CenterX, berth.Center.X), form.Number(Field.CenterZ, berth.Center.Y));
        if (form.Problem is { } problem) return (null, problem);

        // A longer or shorter berth grows from the pier outward; a spot ashore, or one moved by hand, from its middle.
        if (!berth.IsOnLand && center == berth.Center) center += berth.Forward * ((berth.Length - length) * 0.5f);

        // A name that only repeats the id, old or new, is the id showing: left unset it follows the next rename too.
        var name = form.Text(Field.Name);
        var repeatsId = string.Equals(name, id, StringComparison.Ordinal) || string.Equals(name, berth.Id, StringComparison.Ordinal);
        var label = name.Length == 0 || repeatsId ? null : name;
        if (id == berth.Id && name == berth.Label) label = berth.Label;

        var changed = berth with
        {
            Id = id,
            Label = label,
            Length = length,
            Width = width,
            MaxDraft = draft,
            HeadingDegrees = heading,
            Center = center,
        };
        if (!berth.IsOnLand)
        {
            changed = changed with
            {
                Services = Enum.TryParse<PierServices>(form.Text(Field.Services), out var services) ? services : null,
                HasFingerPiers = form.Text(Field.Fingers) == Yes,
            };
        }

        return (changed, null);
    }

    private static List<DesignerPromptField> Fields(IMarinaVisualizer marina, Berth berth)
    {
        var place = berth.IsOnLand
            ? new DesignerPromptField(Strings.BerthFieldLand, marina.GetLandArea(berth.LandAreaId!)?.DisplayName ?? berth.LandAreaId!)
            : new DesignerPromptField(Strings.BerthFieldPier, marina.GetPier(berth.PierId!)?.Name ?? berth.PierId!);

        List<DesignerPromptField> fields =
        [
            Half(Strings.BerthFieldId, berth.Id, Strings.BerthFieldIdHint),
            Half(Strings.BerthFieldName, berth.Label ?? string.Empty, Strings.BerthFieldNameHint),
            place with { IsReadOnly = true },
            Half(Strings.BerthLength, Show(berth.Length)),
            Half(Strings.BerthWidth, Show(berth.Width)),
            Half(Strings.BerthFieldDraft, berth.MaxDraft is { } draft ? Show(draft) : string.Empty, Strings.BerthFieldDraftHint),
            Half(Strings.BerthFieldHeading, Show(berth.HeadingDegrees), Strings.BerthFieldHeadingHint),
            Half(Strings.BerthFieldCenterX, Show(berth.Center.X), Strings.BerthFieldCenterXHint),
            Half(Strings.BerthFieldCenterZ, Show(berth.Center.Y), Strings.BerthFieldCenterZHint),
        ];
        if (berth.IsOnLand) return fields;

        var offered = (marina.GetPier(berth.PierId!)?.Services ?? PierServices.None).GetDisplayName();
        fields.Add(new DesignerPromptField(Strings.BerthFieldServices, berth.Services?.ToString() ?? string.Empty)
        {
            Choices =
            [
                new DesignerPromptChoice(string.Empty, Strings.Format(Strings.BerthServicesFromPier, offered)),
                .. new[] { PierServices.None, PierServices.Power, PierServices.Water, PierServices.PowerAndWater }
                    .Select(services => new DesignerPromptChoice(services.ToString(), services.GetDisplayName())),
            ],
        });
        fields.Add(new DesignerPromptField(Strings.BerthFieldFingers, berth.HasFingerPiers ? Yes : No)
        {
            Choices = [new DesignerPromptChoice(Yes, Strings.DialogYes), new DesignerPromptChoice(No, Strings.DialogNo)],
        });
        return fields;
    }

    private static DesignerPromptField Half(string label, string value, string? hint = null) => new(label, value, hint) { IsHalf = true };

    /// <summary>A number to the centimetre, with the user's own decimal mark.</summary>
    private static string Show(float value) => value.ToString("0.##", CultureInfo.CurrentCulture);

    /// <summary>The values typed, read field by field, keeping the first thing wrong with them.</summary>
    private sealed class Form(IReadOnlyList<DesignerPromptField> shown, IReadOnlyList<string> values)
    {
        public string? Problem { get; private set; }

        public string Text(Field field) => (int)field < values.Count ? values[(int)field].Trim() : shown[(int)field].Value;

        /// <summary>The number in a field. One left as it was shown stays exactly what it was, rounding and limits aside.</summary>
        public float Number(Field field, float current, DesignerSettingRange? limits = null)
        {
            var text = Text(field);
            if (string.Equals(text, shown[(int)field].Value, StringComparison.Ordinal)) return current;

            // Either decimal mark will do, whatever the computer's own is.
            if (!float.TryParse(text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var number) || !float.IsFinite(number))
            {
                Problem ??= Strings.Format(Strings.BerthNumberInvalid, shown[(int)field].Label);
                return current;
            }

            if (limits is { } range && !range.Contains(number))
            {
                Problem ??= Strings.Format(Strings.BerthNumberRange, shown[(int)field].Label, Show(range.Minimum), Show(range.Maximum));
                return current;
            }

            return number;
        }
    }
}
