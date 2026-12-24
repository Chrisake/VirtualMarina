using VirtualMarina.Core.Resources;

namespace VirtualMarina.Core.Api;

/// <summary>Which piers get their name written along their deck. Set through <see cref="MarinaVisualizer.PierLabelMode"/>.</summary>
public enum PierLabelMode
{
    /// <summary>No labels (default).</summary>
    None = 0,

    /// <summary>Every pier.</summary>
    All = 1,
}

/// <summary>Helpers for <see cref="PierLabelMode"/>.</summary>
public static class PierLabelModeExtensions
{
    /// <summary>Human-readable name, e.g. "All", for UI pickers.</summary>
    public static string GetDisplayName(this PierLabelMode mode) => mode switch
    {
        PierLabelMode.None => Strings.PierLabelsNone,
        PierLabelMode.All => Strings.PierLabelsAll,
        _ => mode.ToString(),
    };
}
