namespace VirtualMarina.Designer;

/// <summary>What the About box says, for each app to lay out.</summary>
/// <param name="Name">The application's name.</param>
/// <param name="Version">Its version, worded: "Version 1.2.0".</param>
/// <param name="Description">One line on what it is for.</param>
/// <param name="Details">What it runs on.</param>
/// <param name="Copyright">The copyright line.</param>
public sealed record AboutInfo(string Name, string Version, string Description, IReadOnlyList<AboutDetail> Details, string Copyright);

/// <summary>One labelled line of the About box.</summary>
/// <param name="Label">What it is, e.g. "Renderer".</param>
/// <param name="Value">Its value.</param>
public sealed record AboutDetail(string Label, string Value);
