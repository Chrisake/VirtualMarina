using System.Globalization;
using VirtualMarina.Resources;

namespace VirtualMarina.Rendering.OpenGL.Resources;

/// <summary>Displayed text of the OpenGL renderer: the errors a host shows when the graphics driver refuses to start it.</summary>
internal static class Strings
{
    private static readonly ResourceText Text = new("VirtualMarina.Rendering.OpenGL.Resources.Strings", typeof(Strings).Assembly);

    /// <summary>Culture used for this assembly's text alone; null (the default) settles it as <see cref="ResourceText.DisplayCulture"/> says.</summary>
    internal static CultureInfo? Culture { get => Text.Culture; set => Text.Culture = value; }

    /// <summary>The text of a resource by name, or the name itself when the resource is missing.</summary>
    internal static string Get(string name) => Text.Get(name);

    /// <summary>Fills the placeholders of a localized format string using the current culture.</summary>
    internal static string Format(string format, params object?[] args) => ResourceText.Format(format, args);

    /// <summary>The neutral language plus every culture a Strings.&lt;culture&gt;.resx (or a host satellite assembly) supplies.</summary>
    internal static IReadOnlyList<CultureInfo> AvailableCultures() => Text.AvailableCultures();

    // ---- Shaders the graphics driver refused ------------------------------------------------------------

    /// <summary>"Linking shader program '{0}' failed: {1}"</summary>
    internal static string ShaderLinkFailed => Get("ShaderLinkFailed");

    /// <summary>"Compiling {0} for '{1}' failed: {2}"</summary>
    internal static string ShaderCompileFailed => Get("ShaderCompileFailed");
}
