using System.Globalization;
using VirtualMarina.Core.Api;
using VirtualMarina.Core.Camera;
using VirtualMarina.Core.Domain;
using VirtualMarina.SampleData.Resources;

namespace VirtualMarina.SampleData;

/// <summary>A fake ERP record kept in <see cref="Berth.ExternalData"/>.</summary>
public sealed record SampleContract(string Number, string Holder, decimal Balance, DateOnly ValidUntil);

/// <summary>
/// What a host ERP typically does with the visualizer's interaction events, shared by both test hosts:
/// fills tooltips and actions, runs actions, and keeps its own objects in <see cref="Berth.ExternalData"/>.
/// </summary>
public sealed class SampleErpIntegration : IDisposable
{
    public const string ContractKey = "Erp.Contract";
    public const string ViewCountKey = "Erp.TooltipViews";

    private readonly MarinaVisualizer _marina;
    private readonly Random _rng;
    private readonly Action<string> _log;
    private readonly TimeProvider _clock;

    /// <param name="marina">The visualizer whose events this integration answers.</param>
    /// <param name="rng">Source of the simulated ERP's randomness; seed it for repeatable runs.</param>
    /// <param name="log">Receives a line per event and action.</param>
    /// <param name="clock">Dates contracts and expected arrivals; the system clock when left out.</param>
    public SampleErpIntegration(MarinaVisualizer marina, Random rng, Action<string> log, TimeProvider? clock = null)
    {
        _marina = marina ?? throw new ArgumentNullException(nameof(marina));
        _rng = rng ?? throw new ArgumentNullException(nameof(rng));
        _log = log ?? (_ => { });
        _clock = clock ?? TimeProvider.System;
        _marina.BerthSelected += OnBerthSelected;
        _marina.MultiBerthSelected += OnMultiBerthSelected;
        _marina.BerthActionInvoked += OnBerthActionInvoked;
    }

    public void Dispose()
    {
        _marina.BerthSelected -= OnBerthSelected;
        _marina.MultiBerthSelected -= OnMultiBerthSelected;
        _marina.BerthActionInvoked -= OnBerthActionInvoked;
    }

    // ---- Events -----------------------------------------------------------------------------------

    private void OnBerthSelected(object? sender, BerthSelectedEventArgs e)
    {
        _log($"BerthSelected    {e.BerthId} reason={e.Reason} new={e.IsNewSelection} button={e.Button}");
        var berth = e.Berth;

        // External data: a per-berth counter and a lazily "loaded" contract object.
        if (e.Reason == SelectionReason.Pointer)
        {
            e.ExternalData[ViewCountKey] = e.ExternalData.Get<int>(ViewCountKey) + 1;
        }

        if (berth.Boat is not null && berth.Status != BerthStatus.Reserved)
        {
            var contract = e.ExternalData.GetOrAdd(ContractKey, () => CreateContract(berth));
            e.Tooltip.AddLine(Strings.Contract, contract.Number);
            e.Tooltip.AddLine(Strings.Balance, contract.Balance.ToString("C", CultureInfo.GetCultureInfo("el-GR")), emphasize: contract.Balance > 0);
        }

        if (berth.Metadata.TryGetValue("DailyRate", out var rate)) e.Tooltip.AddLine(Strings.DailyRate, rate);
        if (e.ExternalData.Get<int>(ViewCountKey) is > 1 and var views) e.Tooltip.Footer = Strings.Format(Strings.OpenedTimes, views);

        // Actions depend on the berth's state.
        var a = e.Actions;
        AddStatusActions(a, berth.Status);

        if (e.MultiBerth is not null) Danger(a.Add("release-berth", Strings.Format(Strings.ReleaseMultiBerth, e.MultiBerth.BerthIds.Count), icon: "⛓"));

        // Moving boats between the water and the boatyard.
        if (berth.Boat is { } stored && berth.Status == BerthStatus.Occupied && e.MultiBerth is null) AddMoveAction(a, berth, stored);

        var contractAction = a.Add("contract", Strings.OpenContract, enabled: berth.Boat is not null, icon: "📄");
        contractAction.BeginGroup = true;
        contractAction.ShortcutText = "Ctrl+O";
        if (berth.Boat is null) contractAction.Description = Strings.NoBoatAssigned;

        a.Add("focus", Strings.FocusTopDown, icon: "🎯");
        a.Add("readonly", Strings.LockBerth, icon: "🔒").BeginGroup = true;
        Danger(a.Add("maintenance", Strings.PutUnderMaintenance, icon: "🛠"));
        a.Add("hide", Strings.HideBerth, icon: "🙈");
    }

    /// <summary>What can be done with a berth in its current state.</summary>
    private static void AddStatusActions(BerthActionCollection a, BerthStatus status)
    {
        switch (status)
        {
            case BerthStatus.Free:
                Primary(a.Add("checkin", Strings.CheckIn, icon: "⚓"));
                a.Add("reserve", Strings.Reserve, icon: "📅");
                break;
            case BerthStatus.Reserved:
                Primary(a.Add("arrive", Strings.MarkArrived, icon: "⚓"));
                Danger(a.Add("cancel", Strings.CancelReservation, icon: "✖"));
                break;
            case BerthStatus.Occupied:
                a.Add("tempfree", Strings.OwnerAway, icon: "⛵");
                Danger(a.Add("checkout", Strings.CheckOut, icon: "⇥"));
                break;
            case BerthStatus.TemporarilyFree:
                Primary(a.Add("returned", Strings.OwnerReturned, icon: "⚓"));
                a.Add("checkout", Strings.EndContract, icon: "⇥");
                break;
        }
    }

    /// <summary>Launching a boat stored ashore, or hauling one out into the boatyard, when there is a free berth that fits.</summary>
    private void AddMoveAction(BerthActionCollection a, Berth berth, Boat stored)
    {
        if (berth.IsOnLand)
        {
            var target = MockMarinaFactory.FindFreeWaterBerth(_marina, stored);
            var launch = a.Add("launch", target is null ? Strings.LaunchNoBerth : Strings.Format(Strings.LaunchTo, target.DisplayName), enabled: target is not null, icon: "🌊");
            launch.BeginGroup = true;
        }
        else
        {
            var target = MockMarinaFactory.FindFreeLandBerth(_marina, stored);
            var haulOut = a.Add("haulout", target is null ? Strings.HaulOutFull : Strings.Format(Strings.HaulOutTo, target.DisplayName), enabled: target is not null, icon: "🏗");
            haulOut.BeginGroup = true;
        }
    }

    private void OnMultiBerthSelected(object? sender, MultiBerthSelectedEventArgs e)
    {
        _log($"MultiSelected   {string.Join(",", e.BerthIds)} reason={e.Reason} button={e.Button}");

        var actionable = e.ActionableBerths;
        var width = actionable.Sum(s => s.Width);
        e.Tooltip.AddLine(Strings.CombinedWidth, string.Format(CultureInfo.CurrentCulture, "{0:0.0} m", width));

        // Any number of berths (two or more) can take one boat alongside.
        var canMoorAlongside = actionable.Count >= 2 && actionable.Count == e.Berths.Count &&
            actionable.All(s => s.Status == BerthStatus.Free && s.MultiBerthId is null) &&
            actionable.All(s => s.PierId is not null) &&
            actionable.Select(s => s.PierId).Distinct(StringComparer.OrdinalIgnoreCase).Count() == 1;
        var moor = e.Actions.Add("moor-alongside", Strings.Format(Strings.MoorAlongsideBerths, actionable.Count), enabled: canMoorAlongside, icon: "🛥");
        moor.Style = BerthActionStyle.Primary;
        if (!canMoorAlongside) moor.Description = Strings.MoorAlongsideNeeds;

        var focus = e.Actions.Add("focus-all", Strings.Format(Strings.FocusAll, e.Berths.Count), icon: "🎯");
        focus.KeepOpen = true;
        e.Actions.Add("tempfree-all", Strings.MarkTemporarilyFree, enabled: actionable.Any(s => s.Status == BerthStatus.Occupied), icon: "⛵");
        Danger(e.Actions.Add("free-all", Strings.Format(Strings.FreeBerths, actionable.Count), enabled: actionable.Count > 0, icon: "⇥"));
        e.Actions.Add("readonly-all", Strings.LockAll, icon: "🔒").BeginGroup = true;
        Danger(e.Actions.Add("maintenance-all", Strings.AllUnderMaintenance, icon: "🛠"));
    }

    private void OnBerthActionInvoked(object? sender, BerthActionInvokedEventArgs e)
    {
        _log($"ActionInvoked   {e.ActionId} on {string.Join(",", e.Berths.Select(s => s.Id))}");
        var berth = e.Berth;
        var ids = e.ActionableBerths.Select(s => s.Id).ToArray();

        switch (e.ActionId)
        {
            case "checkin":
                _marina.AssignBoat(berth.Id, MockMarinaFactory.CreateBoatForBerth(berth, _rng));
                break;
            case "reserve":
                _marina.ReserveBerth(berth.Id, MockMarinaFactory.CreateBoatForBerth(berth, _rng) with { ExpectedArrival = _clock.GetLocalNow().AddHours(_rng.Next(2, 48)) });
                break;
            case "arrive":
            case "returned":
                _marina.SetBerthStatus(berth.Id, BerthStatus.Occupied, berth.Boat is { } b ? b with { ExpectedArrival = null } : null);
                break;
            case "cancel":
            case "checkout":
                berth.ExternalData.Remove(ContractKey);
                _marina.ReleaseBerth(berth.Id);
                break;
            case "tempfree":
                _marina.MarkTemporarilyFree(berth.Id, berth.Boat is { } away ? away with { ExpectedArrival = _clock.GetLocalNow().AddDays(7) } : null);
                break;
            case "launch":
            case "haulout":
                MoveBoat(berth, e.ActionId == "launch");
                break;
            case "release-berth":
                if (berth.MultiBerthId is { } multiBerthId) _marina.ReleaseMultiBerth(multiBerthId);
                break;
            case "contract":
                var contract = berth.ExternalData.Get<SampleContract>(ContractKey);
                _log(Strings.Format(Strings.LogWouldOpenContract, contract?.Number ?? Strings.LogNoContract, berth.Boat?.Name));
                e.KeepPopupOpen = true;
                break;
            case "focus":
            case "focus-all":
                _marina.FocusBerths(e.Berths.Select(s => s.Id), CameraAngle.TopDown);
                e.KeepPopupOpen = true;
                break;
            case "readonly":
            case "readonly-all":
                _marina.SetBerthFlags(ids, readOnly: true);
                break;
            case "maintenance":
            case "maintenance-all":
                _marina.SetBerthFlags(ids, disabled: true);
                break;
            case "hide":
                _marina.SetBerthVisible(berth.Id, false);
                break;
            case "moor-alongside":
                MoorYachtAlongside(ids);
                break;
            case "tempfree-all":
                _marina.BatchUpdate(e.ActionableBerths.Where(s => s.Status == BerthStatus.Occupied).Select(s => BerthUpdate.TemporarilyFree(s.Id)));
                break;
            case "free-all":
                _marina.BatchUpdate(ids.Select(BerthUpdate.Free));
                break;
        }
    }

    // ---- Helpers for host buttons -----------------------------------------------------------------

    /// <summary>Moors a generated yacht alongside the given berths. Returns the berth, or null when not possible.</summary>
    public MultiBerth? MoorYachtAlongside(IReadOnlyList<string> berthIds)
    {
        var berths = berthIds.Select(_marina.GetBerth).OfType<Berth>().ToList();
        if (berths.Count < 2)
        {
            _log(Strings.LogSelectTwoBerths);
            return null;
        }

        var span = berths.Sum(s => s.Width);
        var depth = berths.Min(s => s.Length);
        var boat = new Boat($"BT-{_rng.Next(10000, 99999)}", Strings.GuestYachtName, BoatType.MotorYacht)
        {
            LengthMeters = MathF.Round(MathF.Max(6f, span - 1.2f), 1),
            BeamMeters = MathF.Round(Math.Clamp((span - 1.2f) * 0.28f, 2.5f, depth - 1.5f), 1),
            OwnerName = Strings.GuestYachtOwner,
        };

        try
        {
            var berth = _marina.MoorAlongside(berths.Select(s => s.Id), boat);
            _log(Strings.Format(Strings.LogYachtAlongside, berth.Id, boat.LengthMeters, string.Join(", ", berth.BerthIds)));
            return berth;
        }
        catch (Exception ex) when (ex is InvalidOperationException or MarinaLayoutException)
        {
            _log(Strings.Format(Strings.LogCannotMoor, ex.Message));
            return null;
        }
    }

    /// <summary>Moves a berth's boat into the water (<paramref name="launch"/>) or up onto a land berth, in one batch.</summary>
    public Berth? MoveBoat(Berth from, bool launch)
    {
        ArgumentNullException.ThrowIfNull(from);
        if (from.Boat is not { } boat) return null;
        var target = launch ? MockMarinaFactory.FindFreeWaterBerth(_marina, boat) : MockMarinaFactory.FindFreeLandBerth(_marina, boat);
        if (target is null)
        {
            _log(launch ? Strings.LogNoBerthFits : Strings.LogBoatyardFull);
            return null;
        }

        var result = _marina.BatchUpdate(new[] { BerthUpdate.Free(from.Id), BerthUpdate.Occupy(target.Id, boat) });
        _log(Strings.Format(launch ? Strings.LogLaunched : Strings.LogHauledOut, boat.Name, from.DisplayName, target.DisplayName, result.AppliedCount));
        _marina.SelectBerth(target.Id, focusCamera: true);
        return _marina.GetBerth(target.Id);
    }

    /// <summary>Clears Disabled / Read-only on every berth and shows hidden ones.</summary>
    public void ResetAllFlags()
    {
        var result = _marina.SetBerthFlags(_marina.GetBerths().Select(s => s.Id), visible: true, disabled: false, readOnly: false);
        _log(Strings.Format(Strings.LogFlagsReset, result.AppliedCount));
    }

    private SampleContract CreateContract(Berth berth)
    {
        var today = _clock.GetLocalNow().Date;
        var number = $"CT-{today.Year}-{_rng.Next(1000, 9999)}";
        _log(Strings.Format(Strings.LogContractLoaded, number, berth.Id));
        return new SampleContract(number, berth.Boat?.OwnerName ?? "-", _rng.Next(0, 4) == 0 ? _rng.Next(50, 900) : 0m, DateOnly.FromDateTime(today.AddMonths(_rng.Next(1, 12))));
    }

    private static void Primary(BerthAction action) => action.Style = BerthActionStyle.Primary;

    private static void Danger(BerthAction action) => action.Style = BerthActionStyle.Danger;
}
