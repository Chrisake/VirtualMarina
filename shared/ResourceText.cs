using System.Collections.Concurrent;
using System.Globalization;
using System.Reflection;
using System.Resources;
using VirtualMarina.Core.Api;

namespace VirtualMarina.Resources;

/// <summary>
/// Looks displayed text up in an assembly's <c>Strings.resx</c>, and works out which translations it carries.
/// </summary>
/// <remarks>
/// <para>
/// Every assembly that shows text keeps its own resources (see <c>Docs/15-localization.md</c>), so each has its own
/// <c>Strings</c> class. Only the machinery underneath was the same in all of them, and that is what lives here: the
/// file is linked into each project rather than referenced, so no assembly has to publish it to the others.
/// </para>
/// <para>Each copy is internal to the assembly it is compiled into, so they do not see or clash with each other.</para>
/// <para>
/// The language is settled here too, the same way for every assembly: see <see cref="DisplayCulture"/>.
/// </para>
/// </remarks>
internal sealed class ResourceText
{
    private readonly ResourceManager _manager;

    /// <summary>Whether there is a translation for a culture, by culture name; asking the resources is slow.</summary>
    private readonly ConcurrentDictionary<string, bool> _translated = new(StringComparer.Ordinal);

    /// <summary>Opens the resources of one assembly.</summary>
    /// <param name="baseName">Root name of the resource, e.g. <c>VirtualMarina.Core.Resources.Strings</c>.</param>
    /// <param name="assembly">The assembly carrying it.</param>
    public ResourceText(string baseName, Assembly assembly) => _manager = new ResourceManager(baseName, assembly);

    /// <summary>Culture used for this assembly's text alone; null (the default) settles it as <see cref="DisplayCulture"/> says.</summary>
    public CultureInfo? Culture { get; set; }

    /// <summary>The culture text is looked up in.</summary>
    /// <remarks>
    /// The first of these that applies: <see cref="Culture"/>; <see cref="MarinaLocalization.Culture"/>;
    /// <see cref="CultureInfo.CurrentCulture"/>, when there is a translation for it; and
    /// <see cref="CultureInfo.CurrentUICulture"/>. The current culture comes before the UI culture because an English
    /// Windows set up for Greece has el-GR for the one and en-US for the other, and its user expects Greek. Without a
    /// translation it is passed over, so an application that only sets the UI culture still gets the language it asked for.
    /// </remarks>
    public CultureInfo DisplayCulture => Culture ?? MarinaLocalization.Culture ?? AmbientCulture();

    /// <summary>The text of a resource by name, or the name itself when the resource is missing.</summary>
    /// <param name="name">Resource key.</param>
    public string Get(string name) => _manager.GetString(name, DisplayCulture) ?? name;

    /// <summary>Fills the placeholders of a localized format string using the current culture.</summary>
    /// <param name="format">The format string, itself usually a resource.</param>
    /// <param name="args">What to put in its placeholders.</param>
    public static string Format(string format, params object?[] args) =>
        string.Format(CultureInfo.CurrentCulture, format, args);

    /// <summary>The neutral language plus every culture a Strings.&lt;culture&gt;.resx (or a host satellite assembly) supplies.</summary>
    public IReadOnlyList<CultureInfo> AvailableCultures()
    {
        var found = new List<CultureInfo> { CultureInfo.InvariantCulture };
        foreach (var culture in CultureInfo.GetCultures(CultureTypes.AllCultures))
        {
            if (culture.Equals(CultureInfo.InvariantCulture)) continue;
            // Only the culture itself, never its parents: that is what tells a real translation from a fallback.
            if (_manager.GetResourceSet(culture, createIfNotExists: true, tryParents: false) is not null) found.Add(culture);
        }

        return found;
    }

    private CultureInfo AmbientCulture()
    {
        var current = CultureInfo.CurrentCulture;
        return IsTranslated(current) ? current : CultureInfo.CurrentUICulture;
    }

    /// <summary>Whether a culture, or a parent of it (el for el-GR), has text of its own rather than falling back to the neutral one.</summary>
    private bool IsTranslated(CultureInfo culture)
    {
        if (_translated.TryGetValue(culture.Name, out var known)) return known;

        var found = false;
        for (var c = culture; !found && !c.Equals(CultureInfo.InvariantCulture); c = c.Parent)
            found = _manager.GetResourceSet(c, createIfNotExists: true, tryParents: false) is not null;

        _translated[culture.Name] = found;
        return found;
    }
}
