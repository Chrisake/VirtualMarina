using System.Globalization;
using VirtualMarina.Resources;

namespace VirtualMarina.TestHost.Blazor.Resources;

/// <summary>Displayed text of the Blazor test host.</summary>
internal static class Strings
{
    private static readonly ResourceText Text = new("VirtualMarina.TestHost.Blazor.Resources.Strings", typeof(Strings).Assembly);

    /// <summary>Culture used for this assembly's text alone; null (the default) settles it as <see cref="ResourceText.DisplayCulture"/> says.</summary>
    internal static CultureInfo? Culture { get => Text.Culture; set => Text.Culture = value; }

    /// <summary>The text of a resource by name, or the name itself when the resource is missing.</summary>
    internal static string Get(string name) => Text.Get(name);

    /// <summary>Fills the placeholders of a localized format string using the current culture.</summary>
    internal static string Format(string format, params object?[] args) => ResourceText.Format(format, args);

    /// <summary>The neutral language plus every culture a Strings.&lt;culture&gt;.resx (or a host satellite assembly) supplies.</summary>
    internal static IReadOnlyList<CultureInfo> AvailableCultures() => Text.AvailableCultures();

    // ---- Page -------------------------------------------------------------------------------------------

    /// <summary>"VirtualMarina – Blazor WebAssembly Test Host"</summary>
    internal static string PageTitle => Get("PageTitle");

    /// <summary>"Click: tooltip · Ctrl/Shift+click: multi-select · Right-click: actions · Left-drag: pan · Right-drag: orbit · Wheel: zoom · Double-click: focus · Esc: close/clear"</summary>
    internal static string MouseHelp => Get("MouseHelp");

    /// <summary>"Starting WebGL…"</summary>
    internal static string StartingWebGl => Get("StartingWebGl");

    /// <summary>"Renderer error: {0}"</summary>
    internal static string RendererError => Get("RendererError");

    /// <summary>"Hover: {0} ({1})"</summary>
    internal static string Hover => Get("Hover");

    /// <summary>"Berth desk"</summary>
    internal static string TabBerthDesk => Get("TabBerthDesk");

    /// <summary>"Designer"</summary>
    internal static string TabDesigner => Get("TabDesigner");

    // ---- Design files -----------------------------------------------------------------------------------

    /// <summary>"Marina"</summary>
    internal static string Marina => Get("Marina");

    /// <summary>"New empty marina"</summary>
    internal static string NewEmptyMarina => Get("NewEmptyMarina");

    /// <summary>"Load sample marina"</summary>
    internal static string LoadSampleMarina => Get("LoadSampleMarina");

    /// <summary>"Export objects"</summary>
    internal static string ExportObjects => Get("ExportObjects");

    /// <summary>"Hide export"</summary>
    internal static string HideExport => Get("HideExport");

    /// <summary>"Save design"</summary>
    internal static string SaveDesign => Get("SaveDesign");

    /// <summary>"New marina"</summary>
    internal static string NewMarinaName => Get("NewMarinaName");

    /// <summary>"marina"</summary>
    internal static string DefaultFileName => Get("DefaultFileName");

    /// <summary>"{0} objects"</summary>
    internal static string ObjectCount => Get("ObjectCount");

    // ---- Selected berths --------------------------------------------------------------------------------

    /// <summary>"Selection"</summary>
    internal static string Selection => Get("Selection");

    /// <summary>"Free"</summary>
    internal static string StatusFree => Get("StatusFree");

    /// <summary>"Occupied"</summary>
    internal static string StatusOccupied => Get("StatusOccupied");

    /// <summary>"Reserved"</summary>
    internal static string StatusReserved => Get("StatusReserved");

    /// <summary>"Temp. free"</summary>
    internal static string StatusTemporarilyFree => Get("StatusTemporarilyFree");

    /// <summary>"Actions…"</summary>
    internal static string Actions => Get("Actions");

    /// <summary>"Focus (top down)"</summary>
    internal static string FocusTopDown => Get("FocusTopDown");

    /// <summary>"Select whole pier / land area"</summary>
    internal static string SelectWholePier => Get("SelectWholePier");

    /// <summary>"Clear"</summary>
    internal static string Clear => Get("Clear");

    /// <summary>"Read-only"</summary>
    internal static string ReadOnly => Get("ReadOnly");

    /// <summary>"Disable"</summary>
    internal static string Disable => Get("Disable");

    /// <summary>"Hide"</summary>
    internal static string Hide => Get("Hide");

    /// <summary>"Reset all flags"</summary>
    internal static string ResetFlags => Get("ResetFlags");

    // ---- Filter, names and camera -----------------------------------------------------------------------

    /// <summary>"Status filter"</summary>
    internal static string StatusFilter => Get("StatusFilter");

    /// <summary>"Free"</summary>
    internal static string FilterFree => Get("FilterFree");

    /// <summary>"Occupied"</summary>
    internal static string FilterOccupied => Get("FilterOccupied");

    /// <summary>"Reserved"</summary>
    internal static string FilterReserved => Get("FilterReserved");

    /// <summary>"Temp. free"</summary>
    internal static string FilterTemporarilyFree => Get("FilterTemporarilyFree");

    /// <summary>"Show all"</summary>
    internal static string ShowAll => Get("ShowAll");

    /// <summary>"Berth labels on the water"</summary>
    internal static string BerthLabels => Get("BerthLabels");

    /// <summary>"Camera"</summary>
    internal static string Camera => Get("Camera");

    /// <summary>"Reset view"</summary>
    internal static string ResetView => Get("ResetView");

    // ---- Space management -------------------------------------------------------------------------------

    /// <summary>"Space management"</summary>
    internal static string SpaceManagement => Get("SpaceManagement");

    /// <summary>"Add guest berth (D)"</summary>
    internal static string AddGuestBerth => Get("AddGuestBerth");

    /// <summary>"Remove selected"</summary>
    internal static string RemoveSelected => Get("RemoveSelected");

    /// <summary>"Batch: 15 random"</summary>
    internal static string RunBatch => Get("RunBatch");

    /// <summary>"Moor yacht alongside selection"</summary>
    internal static string MoorYacht => Get("MoorYacht");

    /// <summary>"Release berth"</summary>
    internal static string ReleaseBerth => Get("ReleaseBerth");

    /// <summary>"Reload layout"</summary>
    internal static string ReloadLayout => Get("ReloadLayout");

    /// <summary>"Toggle blue/purple"</summary>
    internal static string ToggleColor => Get("ToggleColor");

    // ---- Statistics -------------------------------------------------------------------------------------

    /// <summary>"Statistics"</summary>
    internal static string Statistics => Get("Statistics");

    /// <summary>"{0} berths"</summary>
    internal static string TotalBerths => Get("TotalBerths");

    /// <summary>"Free {0}"</summary>
    internal static string CountFree => Get("CountFree");

    /// <summary>"Occupied {0}"</summary>
    internal static string CountOccupied => Get("CountOccupied");

    /// <summary>"Reserved {0}"</summary>
    internal static string CountReserved => Get("CountReserved");

    /// <summary>"Temp. free {0}"</summary>
    internal static string CountTemporarilyFree => Get("CountTemporarilyFree");

    /// <summary>"Occupancy {0:P0}"</summary>
    internal static string Occupancy => Get("Occupancy");

    /// <summary>"Events raised by the library"</summary>
    internal static string Events => Get("Events");

    // ---- Berth details ----------------------------------------------------------------------------------

    /// <summary>"Click a berth or boat in the 3D view. Ctrl+click or Shift+click to select several, right-click for actions."</summary>
    internal static string DetailsNothing => Get("DetailsNothing");

    /// <summary>"{0} berths selected (primary last):"</summary>
    internal static string DetailsSeveral => Get("DetailsSeveral");

    /// <summary>"Berth:    {0} ({1})"</summary>
    internal static string DetailsBerth => Get("DetailsBerth");

    /// <summary>"Land:    {0} (stored ashore)"</summary>
    internal static string DetailsLand => Get("DetailsLand");

    /// <summary>"Pier:    {0} ({1})"</summary>
    internal static string DetailsPier => Get("DetailsPier");

    /// <summary>"Pier:    {0} ({1}, single-sided)"</summary>
    internal static string DetailsPierSingleSided => Get("DetailsPierSingleSided");

    /// <summary>"Status:  {0}"</summary>
    internal static string DetailsStatus => Get("DetailsStatus");

    /// <summary>"Size:    {0:0.0} m x {1:0.0} m, draft {2} m"</summary>
    internal static string DetailsSize => Get("DetailsSize");

    /// <summary>"Boat:    {0} ({1})"</summary>
    internal static string DetailsBoat => Get("DetailsBoat");

    /// <summary>"         {0:0.0} m x {1:0.0} m, {2}"</summary>
    internal static string DetailsBoatSize => Get("DetailsBoatSize");

    /// <summary>"Owner:   {0}"</summary>
    internal static string DetailsOwner => Get("DetailsOwner");

    /// <summary>"ETA:     {0:g}"</summary>
    internal static string DetailsEta => Get("DetailsEta");

    /// <summary>"Berth:   {0} ({1})"</summary>
    internal static string DetailsMultiBerth => Get("DetailsMultiBerth");

    /// <summary>"Flags:   read-only"</summary>
    internal static string DetailsReadOnly => Get("DetailsReadOnly");

    // ---- Event log --------------------------------------------------------------------------------------

    /// <summary>"Loaded design   {0}: {1} berths, format {2}"</summary>
    internal static string LogLoadedDesign => Get("LogLoadedDesign");

    /// <summary>"Saved design    {0} berths"</summary>
    internal static string LogSavedDesign => Get("LogSavedDesign");

    /// <summary>"Designer        on"</summary>
    internal static string LogDesignerOn => Get("LogDesignerOn");

    /// <summary>"Designer        off"</summary>
    internal static string LogDesignerOff => Get("LogDesignerOff");

    /// <summary>"DesignTool      {0}"</summary>
    internal static string LogTool => Get("LogTool");

    /// <summary>"Drawing         {0} {1} ({2} pts)"</summary>
    internal static string LogDrawing => Get("LogDrawing");

    /// <summary>"Drawing         {0} {1} ({2} pts, last {3})"</summary>
    internal static string LogDrawingLast => Get("LogDrawingLast");

    /// <summary>"Created         land {0} {1} {2} corners {3:0} m²"</summary>
    internal static string LogCreatedLand => Get("LogCreatedLand");

    /// <summary>"Created         pier {0} {1} {2}x{3} m {4}"</summary>
    internal static string LogCreatedPier => Get("LogCreatedPier");

    /// <summary>"Created         {0} berth(s) {1}"</summary>
    internal static string LogCreatedBerths => Get("LogCreatedBerths");

    /// <summary>"Erased          {0} ({1} berths)"</summary>
    internal static string LogErased => Get("LogErased");

    /// <summary>"ScaleLine       {0} m at the current scale"</summary>
    internal static string LogScaleLine => Get("LogScaleLine");

    /// <summary>"ReferenceImage  {0} {1:0.####} m/px center {2}"</summary>
    internal static string LogReferenceImage => Get("LogReferenceImage");

    /// <summary>"SetSelection    {0} selected on land area {1}; skipped: {2}"</summary>
    internal static string LogSelectedOnLand => Get("LogSelectedOnLand");

    /// <summary>"SetSelection    {0} selected on pier {1}; skipped: {2}"</summary>
    internal static string LogSelectedOnPier => Get("LogSelectedOnPier");

    /// <summary>"none"</summary>
    internal static string LogNone => Get("LogNone");

    /// <summary>"Pier D guest berths are full."</summary>
    internal static string LogGuestFull => Get("LogGuestFull");

    /// <summary>"Select a berth of a multi-berth first."</summary>
    internal static string LogSelectMultiBerth => Get("LogSelectMultiBerth");
}
