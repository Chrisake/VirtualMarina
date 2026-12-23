using System.Numerics;
using VirtualMarina.Core.Domain;
using VirtualMarina.Core.Resources;

namespace VirtualMarina.Core.Design;

/// <summary>Changing piers and land areas that are already there.</summary>
public sealed partial class MarinaDesigner
{
    /// <summary>
    /// A pier or land area was changed: moved, made longer or shorter, given another outline or other properties, with a tool or
    /// with <see cref="MovePier"/>, <see cref="ResizePier"/>, <see cref="EditPier"/> or <see cref="EditLandArea"/>.
    /// </summary>
    public event EventHandler<DesignElementEditedEventArgs>? ElementEdited;

    /// <summary>
    /// Moves a pier with its berths and dividers, as one step for <see cref="Undo"/>. Raises <see cref="ElementEdited"/>.
    /// Returns the pier as it now stands.
    /// </summary>
    /// <param name="pierId">The pier.</param>
    /// <param name="offset">How far, in plan coordinates (X = world X, Y = world Z).</param>
    /// <exception cref="ArgumentException">The offset is not a finite distance.</exception>
    /// <exception cref="KeyNotFoundException">No pier has this id.</exception>
    /// <exception cref="InvalidOperationException">
    /// The pier or one of its berths would lie on another pier or berth, a berth would lie on land, or one shares a boat with a
    /// berth of another pier. Nothing was moved.
    /// </exception>
    /// <example><code>designer.MovePier("A", new Vector2(5, 0)); // 5 m to the east</code></example>
    public Pier MovePier(string pierId, Vector2 offset)
    {
        var pier = RequirePier(pierId);
        if (!float.IsFinite(offset.X) || !float.IsFinite(offset.Y)) throw new ArgumentException(null, nameof(offset));
        return ChangePier(PierChangePlanner.Carry(Marina, pier, pier with { Start = pier.Start + offset }), Strings.Format(Strings.UndoMovePier, pier.Id));
    }

    /// <summary>
    /// Makes a pier longer or shorter, as one step for <see cref="Undo"/>. Berths and dividers down its sides stay where they are;
    /// those at its head go along with the far end. Raises <see cref="ElementEdited"/>. Returns the pier as it now stands.
    /// </summary>
    /// <param name="pierId">The pier.</param>
    /// <param name="length">Its new length in meters, at least <see cref="MinimumPierLength"/>.</param>
    /// <param name="fromStart">False (default) moves the far end; true moves the start (usually the shore end) and leaves the far end.</param>
    /// <exception cref="ArgumentException">The length is too short, or not a number.</exception>
    /// <exception cref="KeyNotFoundException">No pier has this id.</exception>
    /// <exception cref="InvalidOperationException">
    /// The middle of a berth would be past the end of the pier, or the pier would run into a berth or another pier. Nothing was changed.
    /// </exception>
    /// <example><code>designer.ResizePier("A", 80);</code></example>
    public Pier ResizePier(string pierId, float length, bool fromStart = false)
    {
        var pier = RequirePier(pierId);
        if (!(length >= MinimumPierLength && float.IsFinite(length))) throw new ArgumentException(Strings.Format(Strings.ErrorPierTooShort, MinimumPierLength), nameof(length));
        return ChangePier(PierChangePlanner.Carry(Marina, pier, PierChangePlanner.Resized(pier, length, fromStart), sidesStay: true), Strings.Format(Strings.UndoResizePier, pier.Id));
    }

    /// <summary>
    /// Changes what the design says about a pier — id, name, start, heading, length, width, deck height, construction, berthing
    /// sides, pedestals — as one step for <see cref="Undo"/>. Berths and dividers go along when it is moved, turned or made
    /// wider; when only its length changes, just those at its head do. Raises <see cref="ElementEdited"/>. Returns the pier as it now stands.
    /// </summary>
    /// <param name="pierId">The pier to change, by the id it has now.</param>
    /// <param name="changed">
    /// The pier as it should be, normally <c>pier with { ... }</c>. Another <see cref="Pier.Id"/> does what
    /// <see cref="ChangePierId"/> does, berth names included. Metadata is the host's and is ignored.
    /// </param>
    /// <exception cref="KeyNotFoundException">No pier has this id.</exception>
    /// <exception cref="InvalidOperationException">
    /// Another pier has the new id, or the change is refused for a reason <see cref="MovePier"/> or <see cref="ResizePier"/> would
    /// be, or takes away a side that has berths. Nothing was changed.
    /// </exception>
    /// <exception cref="MarinaLayoutException">The pier is not valid as asked for; nothing was changed.</exception>
    /// <example><code>designer.EditPier("A", marina.GetPier("A")! with { Width = 4, Type = PierType.Concrete });</code></example>
    public Pier EditPier(string pierId, Pier changed)
    {
        var existing = RequirePier(pierId);
        ArgumentNullException.ThrowIfNull(changed);
        var description = Strings.Format(Strings.UndoEditPier, existing.Id);

        using (BeginUpdate())
        using (var step = BeginStep(description))
        {
            // The new id may bring a new generated name along, which stands unless another was asked for.
            var current = string.Equals(existing.Id, changed.Id, StringComparison.Ordinal) ? existing : ChangePierId(existing.Id, changed.Id);
            var name = string.Equals(changed.Name, existing.Name, StringComparison.Ordinal) ? current.Name : changed.Name;
            var wanted = changed with { Id = current.Id, Name = name, Metadata = current.Metadata };
            if (wanted != current) ApplyPierChange(PierChangePlanner.Carry(Marina, current, wanted), description);
            step.Complete();

            var edited = Marina.GetPier(current.Id)!;
            if (edited != existing) RaiseElementEdited(edited, existing, description);
            return edited;
        }
    }

    /// <summary>
    /// Changes what the design says about a land area — name, surface, height and outline — as one step for <see cref="Undo"/>.
    /// Trees left outside a new outline are taken away. Raises <see cref="ElementEdited"/>. Returns the land area as it now stands.
    /// </summary>
    /// <param name="landAreaId">The land area.</param>
    /// <param name="changed">
    /// The land area as it should be, normally <c>land with { ... }</c>. Its id, trees and metadata are ignored.
    /// </param>
    /// <exception cref="KeyNotFoundException">No land area has this id.</exception>
    /// <exception cref="InvalidOperationException">
    /// The outline has fewer than three corners or crosses itself, or would leave a berth ashore outside it or one afloat on it.
    /// Nothing was changed.
    /// </exception>
    /// <exception cref="MarinaLayoutException">The land area is not valid as asked for; nothing was changed.</exception>
    /// <example><code>designer.EditLandArea("quay-1", marina.GetLandArea("quay-1")! with { Height = 1.5f });</code></example>
    public LandArea EditLandArea(string landAreaId, LandArea changed) => ReshapeLandArea(landAreaId, changed, null);

    /// <summary><see cref="EditLandArea"/> under a name of its own in the history, or null for the usual one.</summary>
    internal LandArea ReshapeLandArea(string landAreaId, LandArea changed, string? description)
    {
        ArgumentNullException.ThrowIfNull(landAreaId);
        ArgumentNullException.ThrowIfNull(changed);
        var existing = Marina.GetLandArea(landAreaId) ?? throw new KeyNotFoundException(Strings.Format(Strings.ErrorLandNotFound, landAreaId));
        description ??= Strings.Format(Strings.UndoEditLandArea, existing.DisplayName);

        var reshaped = !existing.Points.SequenceEqual(changed.Points);
        if (reshaped && LandOutlinePlanner.Problem(Marina, existing, changed.Points) is { } problem) throw new InvalidOperationException(problem);

        var wanted = changed with { Id = existing.Id, Trees = existing.Trees, Metadata = existing.Metadata };
        if (!reshaped) wanted = wanted with { Points = existing.Points };
        else wanted = wanted with { Trees = existing.Trees.Where(tree => wanted.Contains(tree.Position) || !existing.Contains(tree.Position)).ToArray() };
        if (wanted == existing) return existing;

        using (BeginUpdate())
        {
            Marina.UpdateLandArea(wanted);
            var edited = Marina.GetLandArea(existing.Id)!;
            var commands = new List<IDesignCommand>();
            var (before, after) = (LandDetails.Of(existing), LandDetails.Of(edited));
            if (before != after) commands.Add(DesignProperties.Changed(DesignProperties.LandDetails, edited.Id, before, after));
            if (reshaped) commands.Add(DesignProperties.Changed(DesignProperties.LandOutline, edited.Id, existing.Points, edited.Points));
            if (edited.Trees.Count != existing.Trees.Count) commands.Add(DesignProperties.Changed(DesignProperties.LandTrees, edited.Id, existing.Trees, edited.Trees));
            RecordStep(description, commands);
            RaiseElementEdited(edited, existing, description);
            return edited;
        }
    }

    /// <summary>
    /// Makes a change the user asked for in the view, which has nobody to throw to: one that is refused is reported through
    /// <see cref="ActionFailed"/>, unless it is <paramref name="alreadySaid"/>.
    /// </summary>
    internal bool TryChange(Action change, string what, out string? refusal, string? alreadySaid = null)
    {
        refusal = null;
        try
        {
            change();
            return true;
        }
        catch (Exception ex) when (ex is InvalidOperationException or KeyNotFoundException or ArgumentException or MarinaLayoutException)
        {
            refusal = ex.Message;
            if (refusal != alreadySaid) ReportFailure(what, ex);
            return false;
        }
    }

    private Pier RequirePier(string pierId)
    {
        ArgumentNullException.ThrowIfNull(pierId);
        return Marina.GetPier(pierId) ?? throw new KeyNotFoundException(Strings.Format(Strings.ErrorPierNotFound, pierId));
    }

    private Pier ChangePier(PierChange change, string description)
    {
        if (change.After == change.Before) return change.Before;
        using (BeginUpdate())
        {
            ApplyPierChange(change, description);
            var changed = Marina.GetPier(change.Before.Id)!;
            RaiseElementEdited(changed, change.Before, description);
            return changed;
        }
    }

    /// <summary>Checks, makes and records a change to a pier and what goes along with it.</summary>
    private void ApplyPierChange(PierChange change, string description)
    {
        if (PierChangePlanner.Problem(Marina, change) is { } problem) throw new InvalidOperationException(problem);

        using (Marina.BeginUpdate())
        {
            // The pier is the one that can be found invalid, so it goes first and nothing has moved when it is.
            Marina.UpdatePier(change.After);
            foreach (var (_, after) in change.Berths) Marina.UpdateBerth(after);
            foreach (var (_, after) in change.Dividers) Marina.UpdateDivider(after);
        }

        var id = change.Before.Id;
        var commands = new List<IDesignCommand>();
        var (place, newPlace) = (PierPlace.Of(change.Before), PierPlace.Of(change.After));
        var (details, newDetails) = (PierDetails.Of(change.Before), PierDetails.Of(change.After));
        if (place != newPlace) commands.Add(DesignProperties.Changed(DesignProperties.PierPlace, id, place, newPlace));
        if (details != newDetails) commands.Add(DesignProperties.Changed(DesignProperties.PierDetails, id, details, newDetails));
        commands.AddRange(change.Berths.Select(entry => DesignProperties.Changed(
            DesignProperties.BerthPlace, entry.Before.Id, (entry.Before.Center, entry.Before.HeadingDegrees), (entry.After.Center, entry.After.HeadingDegrees))));
        commands.AddRange(change.Dividers.Select(entry => DesignProperties.Changed(
            DesignProperties.DividerPlace, entry.Before.Id, (entry.Before.Start, entry.Before.HeadingDegrees), (entry.After.Start, entry.After.HeadingDegrees))));
        RecordStep(description, commands);
    }

    private void RaiseElementEdited(object element, object previous, string description)
    {
        InvalidateOverlay();
        ElementEdited?.Invoke(this, new DesignElementEditedEventArgs(element, previous, description));
        RaiseStateChanged();
    }
}
