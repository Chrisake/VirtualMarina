using System.Globalization;
using VirtualMarina.Resources;

namespace VirtualMarina.TestHost.WinForms.Resources;

/// <summary>Displayed text of the WinForms test host.</summary>
internal static class Strings
{
    private static readonly ResourceText Text = new("VirtualMarina.TestHost.WinForms.Resources.Strings", typeof(Strings).Assembly);

    /// <summary>Culture used for this assembly's text alone; null (the default) settles it as <see cref="ResourceText.DisplayCulture"/> says.</summary>
    internal static CultureInfo? Culture { get => Text.Culture; set => Text.Culture = value; }

    /// <summary>The text of a resource by name, or the name itself when the resource is missing.</summary>
    internal static string Get(string name) => Text.Get(name);

    /// <summary>Fills the placeholders of a localized format string using the current culture.</summary>
    internal static string Format(string format, params object?[] args) => ResourceText.Format(format, args);

    /// <summary>The neutral language plus every culture a Strings.&lt;culture&gt;.resx (or a host satellite assembly) supplies.</summary>
    internal static IReadOnlyList<CultureInfo> AvailableCultures() => Text.AvailableCultures();

    // ---- Main window ------------------------------------------------------------------------------------

    /// <summary>"VirtualMarina – Berth Desk (WinForms sample)"</summary>
    internal static string WindowTitle => Get("WindowTitle");

    /// <summary>"Events raised by the library"</summary>
    internal static string GroupEvents => Get("GroupEvents");

    /// <summary>"View"</summary>
    internal static string GroupView => Get("GroupView");

    /// <summary>"Selected berth"</summary>
    internal static string GroupBerth => Get("GroupBerth");

    /// <summary>"Reset view"</summary>
    internal static string ResetView => Get("ResetView");

    /// <summary>"Camera:"</summary>
    internal static string Camera => Get("Camera");

    /// <summary>"Berth names:"</summary>
    internal static string BerthNames => Get("BerthNames");

    /// <summary>"None"</summary>
    internal static string LabelsNone => Get("LabelsNone");

    /// <summary>"Only free berths"</summary>
    internal static string LabelsOnlyFree => Get("LabelsOnlyFree");

    /// <summary>"Non-occupied berths"</summary>
    internal static string LabelsNonOccupied => Get("LabelsNonOccupied");

    /// <summary>"All berths"</summary>
    internal static string LabelsAll => Get("LabelsAll");

    /// <summary>"Free"</summary>
    internal static string FilterFree => Get("FilterFree");

    /// <summary>"Occupied"</summary>
    internal static string FilterOccupied => Get("FilterOccupied");

    /// <summary>"Reserved"</summary>
    internal static string FilterReserved => Get("FilterReserved");

    /// <summary>"Temporarily free"</summary>
    internal static string FilterTemporarilyFree => Get("FilterTemporarilyFree");

    /// <summary>"Click: info | Ctrl/Shift+click: multi-select | Right-click: actions | Drag: pan | Right-drag: orbit | Wheel: zoom | Esc: close"</summary>
    internal static string MouseHelp => Get("MouseHelp");

    /// <summary>"Camera: yaw {0:0}°, pitch {1:0}°, distance {2:0} m"</summary>
    internal static string CameraPose => Get("CameraPose");

    /// <summary>"{0} berths · {1} free · {2} occupied · {3} reserved · {4} temp. free · {5:P0} occupancy"</summary>
    internal static string Statistics => Get("Statistics");

    // ---- Berth buttons ----------------------------------------------------------------------------------

    /// <summary>"Check in"</summary>
    internal static string CheckIn => Get("CheckIn");

    /// <summary>"Reserve"</summary>
    internal static string Reserve => Get("Reserve");

    /// <summary>"Owner away"</summary>
    internal static string OwnerAway => Get("OwnerAway");

    /// <summary>"Check out"</summary>
    internal static string CheckOut => Get("CheckOut");

    /// <summary>"Focus (top down)"</summary>
    internal static string FocusTopDown => Get("FocusTopDown");

    /// <summary>"Show actions…"</summary>
    internal static string ShowActions => Get("ShowActions");

    /// <summary>"Select pier / land"</summary>
    internal static string SelectPier => Get("SelectPier");

    /// <summary>"Maintenance (disable)"</summary>
    internal static string Maintenance => Get("Maintenance");

    /// <summary>"Lock (read-only)"</summary>
    internal static string Lock => Get("Lock");

    /// <summary>"Enable all berths"</summary>
    internal static string EnableAll => Get("EnableAll");

    /// <summary>"Moor yacht alongside selection"</summary>
    internal static string MoorYacht => Get("MoorYacht");

    /// <summary>"Release multi-berth"</summary>
    internal static string ReleaseMultiBerth => Get("ReleaseMultiBerth");

    // ---- Menu -------------------------------------------------------------------------------------------

    /// <summary>"&amp;File"</summary>
    internal static string MenuFile => Get("MenuFile");

    /// <summary>"&amp;Open design…"</summary>
    internal static string MenuOpenDesign => Get("MenuOpenDesign");

    /// <summary>"&amp;Save design…"</summary>
    internal static string MenuSaveDesign => Get("MenuSaveDesign");

    /// <summary>"E&amp;xit"</summary>
    internal static string MenuExit => Get("MenuExit");

    /// <summary>"&amp;Edit"</summary>
    internal static string MenuEdit => Get("MenuEdit");

    /// <summary>"&amp;Undo"</summary>
    internal static string MenuUndo => Get("MenuUndo");

    /// <summary>"&amp;Redo"</summary>
    internal static string MenuRedo => Get("MenuRedo");

    /// <summary>"&amp;View"</summary>
    internal static string MenuView => Get("MenuView");

    /// <summary>"&amp;Reset view"</summary>
    internal static string MenuResetView => Get("MenuResetView");

    // ---- Tabs and design files --------------------------------------------------------------------------

    /// <summary>"Berth desk"</summary>
    internal static string TabBerthDesk => Get("TabBerthDesk");

    /// <summary>"Designer"</summary>
    internal static string TabDesigner => Get("TabDesigner");

    /// <summary>"Appearance"</summary>
    internal static string TabAppearance => Get("TabAppearance");

    /// <summary>"New empty marina"</summary>
    internal static string NewEmptyMarina => Get("NewEmptyMarina");

    /// <summary>"Load sample marina"</summary>
    internal static string LoadSampleMarina => Get("LoadSampleMarina");

    /// <summary>"Export objects…"</summary>
    internal static string ExportObjects => Get("ExportObjects");

    /// <summary>"Open design…"</summary>
    internal static string OpenDesign => Get("OpenDesign");

    /// <summary>"Save design…"</summary>
    internal static string SaveDesign => Get("SaveDesign");

    /// <summary>"New marina"</summary>
    internal static string NewMarinaName => Get("NewMarinaName");

    /// <summary>"Open a marina design"</summary>
    internal static string OpenDesignTitle => Get("OpenDesignTitle");

    /// <summary>"Save the marina design"</summary>
    internal static string SaveDesignTitle => Get("SaveDesignTitle");

    /// <summary>"Open design"</summary>
    internal static string OpenDesignCaption => Get("OpenDesignCaption");

    /// <summary>"Save design"</summary>
    internal static string SaveDesignCaption => Get("SaveDesignCaption");

    /// <summary>"marina"</summary>
    internal static string DefaultFileName => Get("DefaultFileName");

    /// <summary>"{0} objects"</summary>
    internal static string ObjectCount => Get("ObjectCount");

    // ---- Popup ------------------------------------------------------------------------------------------

    /// <summary>"Checked in"</summary>
    internal static string CheckedIn => Get("CheckedIn");

    /// <summary>"Boat arrived"</summary>
    internal static string BoatArrived => Get("BoatArrived");

    /// <summary>"Cancel reservation"</summary>
    internal static string CancelReservation => Get("CancelReservation");

    /// <summary>"Owner away (temporarily free)"</summary>
    internal static string OwnerAwayAction => Get("OwnerAwayAction");

    /// <summary>"Owner returned"</summary>
    internal static string OwnerReturned => Get("OwnerReturned");

    /// <summary>"End contract"</summary>
    internal static string EndContract => Get("EndContract");

    /// <summary>"Focus camera"</summary>
    internal static string FocusCamera => Get("FocusCamera");

    /// <summary>"Maintenance (disable)"</summary>
    internal static string MaintenanceAction => Get("MaintenanceAction");

    /// <summary>"Lock (read-only)"</summary>
    internal static string LockAction => Get("LockAction");

    /// <summary>"Moor one yacht alongside"</summary>
    internal static string MoorOneYacht => Get("MoorOneYacht");

    /// <summary>"Needs two or more free berths on the same pier."</summary>
    internal static string MoorNeeds => Get("MoorNeeds");

    /// <summary>"Check out {0} berths"</summary>
    internal static string CheckOutBerths => Get("CheckOutBerths");

    /// <summary>"Focus camera on all"</summary>
    internal static string FocusCameraAll => Get("FocusCameraAll");

    /// <summary>"Maintenance (disable all)"</summary>
    internal static string MaintenanceAll => Get("MaintenanceAll");

    // ---- Messages ---------------------------------------------------------------------------------------

    /// <summary>"Render error"</summary>
    internal static string RenderErrorTitle => Get("RenderErrorTitle");

    /// <summary>"The 3D view could not draw the marina:  {0}  Try again?"</summary>
    internal static string RenderErrorBody => Get("RenderErrorBody");

    /// <summary>"Moor alongside"</summary>
    internal static string MoorAlongsideTitle => Get("MoorAlongsideTitle");

    /// <summary>"Select two or more free berths on the same pier (Ctrl+click or Shift+click)."</summary>
    internal static string MoorAlongsideSelect => Get("MoorAlongsideSelect");

    /// <summary>"Visiting yacht"</summary>
    internal static string VisitingYacht => Get("VisitingYacht");

    // ---- Berth details ----------------------------------------------------------------------------------

    /// <summary>"Click a berth in the 3D view."</summary>
    internal static string DetailsNothing => Get("DetailsNothing");

    /// <summary>"Ctrl+click or Shift+click selects several, right-click shows actions."</summary>
    internal static string DetailsNothingMore => Get("DetailsNothingMore");

    /// <summary>"{0} berths selected:"</summary>
    internal static string DetailsSeveral => Get("DetailsSeveral");

    /// <summary>"on land: {0}"</summary>
    internal static string DetailsOnLand => Get("DetailsOnLand");

    /// <summary>"Berth:   {0}  ({1})"</summary>
    internal static string DetailsBerth => Get("DetailsBerth");

    /// <summary>"Status:  {0}"</summary>
    internal static string DetailsStatus => Get("DetailsStatus");

    /// <summary>"Status:  {0} (locked)"</summary>
    internal static string DetailsStatusLocked => Get("DetailsStatusLocked");

    /// <summary>"Size:    {0:0.0} x {1:0.0} m"</summary>
    internal static string DetailsSize => Get("DetailsSize");

    /// <summary>"Boat:    {0} ({1}, {2:0.0} m)"</summary>
    internal static string DetailsBoat => Get("DetailsBoat");

    /// <summary>"Owner:   {0}"</summary>
    internal static string DetailsOwner => Get("DetailsOwner");

    /// <summary>"Berth:   part of multi-berth {0}"</summary>
    internal static string DetailsMultiBerth => Get("DetailsMultiBerth");

    /// <summary>"Checked in: {0:g}"</summary>
    internal static string DetailsCheckedIn => Get("DetailsCheckedIn");

    // ---- Event log --------------------------------------------------------------------------------------

    /// <summary>"Designer on"</summary>
    internal static string LogDesignerOn => Get("LogDesignerOn");

    /// <summary>"Designer off"</summary>
    internal static string LogDesignerOff => Get("LogDesignerOff");

    /// <summary>"Tool: {0}"</summary>
    internal static string LogTool => Get("LogTool");

    /// <summary>"Drawing {0}: {1}, {2} point(s)"</summary>
    internal static string LogDrawing => Get("LogDrawing");

    /// <summary>", last {0}"</summary>
    internal static string LogDrawingLast => Get("LogDrawingLast");

    /// <summary>"Created land area {0} ({1}, {2} corners, {3:0} m²)"</summary>
    internal static string LogCreatedLand => Get("LogCreatedLand");

    /// <summary>"Created pier {0} ({1}, {2:0.0} x {3:0.0} m, {4})"</summary>
    internal static string LogCreatedPier => Get("LogCreatedPier");

    /// <summary>"Created {0} berth(s): {1}"</summary>
    internal static string LogCreatedBerths => Get("LogCreatedBerths");

    /// <summary>"Erased {0} {1} ({2} berth(s), {3} divider(s))"</summary>
    internal static string LogErased => Get("LogErased");

    /// <summary>"Undone: {0} ({1} step(s) left)"</summary>
    internal static string LogUndone => Get("LogUndone");

    /// <summary>"Scale line drawn: {0:0.0} m at the current image scale"</summary>
    internal static string LogScaleLine => Get("LogScaleLine");

    /// <summary>"{0} trees on {1} now (had {2})"</summary>
    internal static string LogTrees => Get("LogTrees");

    /// <summary>"Reference image {0}: {1:0.####} m/px, center {2}"</summary>
    internal static string LogReferenceImage => Get("LogReferenceImage");

    /// <summary>"Loaded {0}: {1} berths, {2} piers, written by {3} in format {4}"</summary>
    internal static string LogLoaded => Get("LogLoaded");

    /// <summary>"an unknown tool"</summary>
    internal static string LogUnknownTool => Get("LogUnknownTool");

    /// <summary>"The design could not be loaded: {0}"</summary>
    internal static string LogLoadFailed => Get("LogLoadFailed");

    /// <summary>"Saved {0}"</summary>
    internal static string LogSaved => Get("LogSaved");

    /// <summary>"The design could not be saved: {0}"</summary>
    internal static string LogSaveFailed => Get("LogSaveFailed");

    /// <summary>"Selected {0} ({1}) by {2}"</summary>
    internal static string LogSelected => Get("LogSelected");

    /// <summary>"Selected {0} berths: {1}"</summary>
    internal static string LogSelectedSeveral => Get("LogSelectedSeveral");

    /// <summary>"Action '{0}' on {1}"</summary>
    internal static string LogAction => Get("LogAction");

    /// <summary>"There is no pier to select yet."</summary>
    internal static string LogNoPier => Get("LogNoPier");

    /// <summary>"Not selected: {0} ({1})"</summary>
    internal static string LogNotSelected => Get("LogNotSelected");

    /// <summary>"Render error: {0}"</summary>
    internal static string LogRenderError => Get("LogRenderError");

    /// <summary>"Select a berth first."</summary>
    internal static string LogSelectFirst => Get("LogSelectFirst");

    // ---- Appearance tab ---------------------------------------------------------------------------------

    /// <summary>"Water and waves"</summary>
    internal static string HeaderWater => Get("HeaderWater");

    /// <summary>"Wave height (m)"</summary>
    internal static string WaveHeight => Get("WaveHeight");

    /// <summary>"Wave frequency"</summary>
    internal static string WaveFrequency => Get("WaveFrequency");

    /// <summary>"Wave speed"</summary>
    internal static string WaveSpeed => Get("WaveSpeed");

    /// <summary>"Sky reflections"</summary>
    internal static string SkyReflections => Get("SkyReflections");

    /// <summary>"Ripples"</summary>
    internal static string Ripples => Get("Ripples");

    /// <summary>"Sun glints"</summary>
    internal static string SunGlints => Get("SunGlints");

    /// <summary>"Boat motion"</summary>
    internal static string BoatMotion => Get("BoatMotion");

    /// <summary>"Fog"</summary>
    internal static string Fog => Get("Fog");

    /// <summary>"Berths and boats"</summary>
    internal static string HeaderBerths => Get("HeaderBerths");

    /// <summary>"Pad opacity"</summary>
    internal static string PadOpacity => Get("PadOpacity");

    /// <summary>"Occupied boats"</summary>
    internal static string OccupiedBoats => Get("OccupiedBoats");

    /// <summary>"Reserved boats"</summary>
    internal static string ReservedBoats => Get("ReservedBoats");

    /// <summary>"Temp. free boats"</summary>
    internal static string TemporarilyFreeBoats => Get("TemporarilyFreeBoats");

    /// <summary>"Marker size"</summary>
    internal static string MarkerSize => Get("MarkerSize");

    /// <summary>"Status buoys"</summary>
    internal static string StatusBuoys => Get("StatusBuoys");

    /// <summary>"Selection marker"</summary>
    internal static string SelectionMarker => Get("SelectionMarker");

    /// <summary>"Pulse selection"</summary>
    internal static string PulseSelection => Get("PulseSelection");

    /// <summary>"Trees"</summary>
    internal static string Trees => Get("Trees");

    /// <summary>"Calm, clear water"</summary>
    internal static string CalmWater => Get("CalmWater");

    /// <summary>"Reset style"</summary>
    internal static string ResetStyle => Get("ResetStyle");
}
