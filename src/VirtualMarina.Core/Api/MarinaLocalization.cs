using System.Globalization;

namespace VirtualMarina.Core.Api;

/// <summary>
/// The language of every piece of text the visualizer, the designer and the host panels display.
/// </summary>
/// <remarks>
/// <para>
/// Text lives in a <c>Strings.resx</c> per assembly. With <see cref="Culture"/> left null the language follows the
/// application: <see cref="CultureInfo.CurrentCulture"/> when there is a translation for it, otherwise
/// <see cref="CultureInfo.CurrentUICulture"/>. So on a computer set up for Greece the text is Greek even where Windows
/// itself is in English, and everywhere else it is in the UI language. <see cref="Culture"/> is the one-line way to
/// choose another for the whole application, including threads started later.
/// </para>
/// <para>
/// English and Greek are shipped. Adding a language means adding a <c>Strings.&lt;culture&gt;.resx</c> next to the
/// neutral file (see <c>Docs/15-localization.md</c>); a culture without a translation falls back to the neutral English
/// text, so nothing ever comes out blank.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// // Before the first window is shown: English, also on a computer set up for Greece.
/// MarinaLocalization.Culture = new CultureInfo("en");
/// </code>
/// </example>
public static class MarinaLocalization
{
    /// <summary>
    /// The culture text is looked up in. Null (the default) follows <see cref="CultureInfo.CurrentCulture"/> when there
    /// is a translation for it, otherwise <see cref="CultureInfo.CurrentUICulture"/>.
    /// Setting it applies to the calling thread and to every thread started afterwards.
    /// </summary>
    /// <remarks>
    /// This is one setting for the whole process, not per window or per user: it also sets
    /// <see cref="CultureInfo.DefaultThreadCurrentUICulture"/>. That suits a desktop application. A Blazor Server
    /// application serves many users from one process, each possibly in a different language, so it should leave this
    /// null and set the current cultures per request or circuit (as ASP.NET Core's request
    /// localization does); the text then follows each user's culture.
    /// </remarks>
    public static CultureInfo? Culture
    {
        get => Resources.Strings.Culture;
        set
        {
            Resources.Strings.Culture = value;
            CultureInfo.DefaultThreadCurrentUICulture = value;
            if (value is not null) CultureInfo.CurrentUICulture = value;
        }
    }

    /// <summary>
    /// The cultures the assembly has text for: the neutral language plus each shipped <c>Strings.&lt;culture&gt;.resx</c>.
    /// </summary>
    /// <remarks>
    /// Built by asking the resources for each installed culture, so it also finds translations added by a host in a
    /// satellite assembly. Useful for filling a language picker.
    /// </remarks>
    public static IReadOnlyList<CultureInfo> AvailableCultures() => Resources.Strings.AvailableCultures();
}
