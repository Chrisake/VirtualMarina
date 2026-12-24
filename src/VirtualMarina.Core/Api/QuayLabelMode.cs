using VirtualMarina.Core.Resources;

namespace VirtualMarina.Core.Api;

/// <summary>Which quays (land areas of kind <see cref="Domain.LandKind.Quay"/>) get their name written on the ground. Set through <see cref="MarinaVisualizer.QuayLabelMode"/>.</summary>
public enum QuayLabelMode
{
    /// <summary>No labels (default).</summary>
    None = 0,

    /// <summary>Every quay.</summary>
    All = 1,
}

/// <summary>Helpers for <see cref="QuayLabelMode"/>.</summary>
public static class QuayLabelModeExtensions
{
    /// <summary>Human-readable name, e.g. "All", for UI pickers.</summary>
    public static string GetDisplayName(this QuayLabelMode mode) => mode switch
    {
        QuayLabelMode.None => Strings.QuayLabelsNone,
        QuayLabelMode.All => Strings.QuayLabelsAll,
        _ => mode.ToString(),
    };
}
