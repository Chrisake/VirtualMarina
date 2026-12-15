using System.Globalization;
using VirtualMarina.Resources;

namespace VirtualMarina.SampleData.Resources;

/// <summary>Displayed text of the sample marina and the simulated ERP both test hosts share.</summary>
internal static class Strings
{
    private static readonly ResourceText Text = new("VirtualMarina.SampleData.Resources.Strings", typeof(Strings).Assembly);

    /// <summary>Culture used for this assembly's text alone; null (the default) settles it as <see cref="ResourceText.DisplayCulture"/> says.</summary>
    internal static CultureInfo? Culture { get => Text.Culture; set => Text.Culture = value; }

    /// <summary>The text of a resource by name, or the name itself when the resource is missing.</summary>
    internal static string Get(string name) => Text.Get(name);

    /// <summary>Fills the placeholders of a localized format string using the current culture.</summary>
    internal static string Format(string format, params object?[] args) => ResourceText.Format(format, args);

    /// <summary>The neutral language plus every culture a Strings.&lt;culture&gt;.resx (or a host satellite assembly) supplies.</summary>
    internal static IReadOnlyList<CultureInfo> AvailableCultures() => Text.AvailableCultures();

    // ---- Sample marina ----------------------------------------------------------------------------------

    /// <summary>"VirtualMarina Test Harbor"</summary>
    internal static string MarinaName => Get("MarinaName");

    /// <summary>"Main quay"</summary>
    internal static string MainQuay => Get("MainQuay");

    /// <summary>"Boatyard"</summary>
    internal static string Boatyard => Get("Boatyard");

    /// <summary>"East mole (maintenance)"</summary>
    internal static string EastMole => Get("EastMole");

    /// <summary>"Park"</summary>
    internal static string Park => Get("Park");

    /// <summary>"Pier A (Concrete)"</summary>
    internal static string PierA => Get("PierA");

    /// <summary>"Pier B"</summary>
    internal static string PierB => Get("PierB");

    /// <summary>"Pier C (Multihulls)"</summary>
    internal static string PierC => Get("PierC");

    /// <summary>"Pier D (Superyacht / PWC)"</summary>
    internal static string PierD => Get("PierD");

    /// <summary>"Pier E (along the mole)"</summary>
    internal static string PierE => Get("PierE");

    /// <summary>"Pier W (quay wall)"</summary>
    internal static string PierW => Get("PierW");

    /// <summary>"{0} (maintenance)"</summary>
    internal static string BerthUnderMaintenance => Get("BerthUnderMaintenance");

    /// <summary>"{0} (lift)"</summary>
    internal static string BerthLift => Get("BerthLift");

    /// <summary>"{0} Guest {1}"</summary>
    internal static string GuestBerthLabel => Get("GuestBerthLabel");

    /// <summary>"Dry storage"</summary>
    internal static string KindDryStorage => Get("KindDryStorage");

    /// <summary>"Guest berth"</summary>
    internal static string KindGuestBerth => Get("KindGuestBerth");

    /// <summary>"Yes"</summary>
    internal static string Yes => Get("Yes");

    // ---- Tooltip ----------------------------------------------------------------------------------------

    /// <summary>"Contract"</summary>
    internal static string Contract => Get("Contract");

    /// <summary>"Balance"</summary>
    internal static string Balance => Get("Balance");

    /// <summary>"Daily rate"</summary>
    internal static string DailyRate => Get("DailyRate");

    /// <summary>"Opened {0} times this session"</summary>
    internal static string OpenedTimes => Get("OpenedTimes");

    /// <summary>"Combined width"</summary>
    internal static string CombinedWidth => Get("CombinedWidth");

    // ---- Actions on one berth ---------------------------------------------------------------------------

    /// <summary>"Check in walk-in boat"</summary>
    internal static string CheckIn => Get("CheckIn");

    /// <summary>"Reserve…"</summary>
    internal static string Reserve => Get("Reserve");

    /// <summary>"Mark arrived"</summary>
    internal static string MarkArrived => Get("MarkArrived");

    /// <summary>"Cancel reservation"</summary>
    internal static string CancelReservation => Get("CancelReservation");

    /// <summary>"Owner away (temporarily free)"</summary>
    internal static string OwnerAway => Get("OwnerAway");

    /// <summary>"Check out"</summary>
    internal static string CheckOut => Get("CheckOut");

    /// <summary>"Owner returned"</summary>
    internal static string OwnerReturned => Get("OwnerReturned");

    /// <summary>"End contract (free berth)"</summary>
    internal static string EndContract => Get("EndContract");

    /// <summary>"Release multi-berth ({0} berths)"</summary>
    internal static string ReleaseMultiBerth => Get("ReleaseMultiBerth");

    /// <summary>"Launch (no free berth fits)"</summary>
    internal static string LaunchNoBerth => Get("LaunchNoBerth");

    /// <summary>"Launch to {0}"</summary>
    internal static string LaunchTo => Get("LaunchTo");

    /// <summary>"Haul out (boatyard full)"</summary>
    internal static string HaulOutFull => Get("HaulOutFull");

    /// <summary>"Haul out to {0}"</summary>
    internal static string HaulOutTo => Get("HaulOutTo");

    /// <summary>"Open contract…"</summary>
    internal static string OpenContract => Get("OpenContract");

    /// <summary>"No boat is assigned to this berth."</summary>
    internal static string NoBoatAssigned => Get("NoBoatAssigned");

    /// <summary>"Focus camera (top down)"</summary>
    internal static string FocusTopDown => Get("FocusTopDown");

    /// <summary>"Lock berth (read-only)"</summary>
    internal static string LockBerth => Get("LockBerth");

    /// <summary>"Put under maintenance (disable)"</summary>
    internal static string PutUnderMaintenance => Get("PutUnderMaintenance");

    /// <summary>"Hide berth"</summary>
    internal static string HideBerth => Get("HideBerth");

    // ---- Actions on several berths ----------------------------------------------------------------------

    /// <summary>"Moor one yacht alongside {0} berths"</summary>
    internal static string MoorAlongsideBerths => Get("MoorAlongsideBerths");

    /// <summary>"Select two or more free berths on the same pier (none read-only)."</summary>
    internal static string MoorAlongsideNeeds => Get("MoorAlongsideNeeds");

    /// <summary>"Focus camera on all {0} (top down)"</summary>
    internal static string FocusAll => Get("FocusAll");

    /// <summary>"Mark occupied berths temporarily free"</summary>
    internal static string MarkTemporarilyFree => Get("MarkTemporarilyFree");

    /// <summary>"Free {0} berth(s)"</summary>
    internal static string FreeBerths => Get("FreeBerths");

    /// <summary>"Lock all (read-only)"</summary>
    internal static string LockAll => Get("LockAll");

    /// <summary>"Put all under maintenance"</summary>
    internal static string AllUnderMaintenance => Get("AllUnderMaintenance");

    // ---- Yacht alongside --------------------------------------------------------------------------------

    /// <summary>"Alongside Guest"</summary>
    internal static string GuestYachtName => Get("GuestYachtName");

    /// <summary>"Visiting yacht"</summary>
    internal static string GuestYachtOwner => Get("GuestYachtOwner");

    // ---- Event log --------------------------------------------------------------------------------------

    /// <summary>"  -&gt; would open contract {0} for {1}"</summary>
    internal static string LogWouldOpenContract => Get("LogWouldOpenContract");

    /// <summary>"(none)"</summary>
    internal static string LogNoContract => Get("LogNoContract");

    /// <summary>"Select at least two berths (Ctrl+click or Shift+click) to moor a yacht alongside."</summary>
    internal static string LogSelectTwoBerths => Get("LogSelectTwoBerths");

    /// <summary>"Berth           {0}: {1:0.0} m yacht alongside {2}"</summary>
    internal static string LogYachtAlongside => Get("LogYachtAlongside");

    /// <summary>"Cannot moor alongside: {0}"</summary>
    internal static string LogCannotMoor => Get("LogCannotMoor");

    /// <summary>"No free berth fits this boat."</summary>
    internal static string LogNoBerthFits => Get("LogNoBerthFits");

    /// <summary>"The boatyard has no free spot for this boat."</summary>
    internal static string LogBoatyardFull => Get("LogBoatyardFull");

    /// <summary>"Launched        {0}: {1} -&gt; {2} (applied {3})"</summary>
    internal static string LogLaunched => Get("LogLaunched");

    /// <summary>"Hauled out      {0}: {1} -&gt; {2} (applied {3})"</summary>
    internal static string LogHauledOut => Get("LogHauledOut");

    /// <summary>"Flags reset on {0} berths"</summary>
    internal static string LogFlagsReset => Get("LogFlagsReset");

    /// <summary>"  -&gt; loaded contract {0} for {1} into ExternalData"</summary>
    internal static string LogContractLoaded => Get("LogContractLoaded");
}
