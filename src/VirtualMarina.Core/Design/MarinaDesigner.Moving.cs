using System.Numerics;
using VirtualMarina.Core.Domain;
using VirtualMarina.Core.Input;
using VirtualMarina.Core.Resources;

namespace VirtualMarina.Core.Design;

/// <summary>Moving berths that are already there.</summary>
public sealed partial class MarinaDesigner
{
    /// <summary>Berths were moved, with the <see cref="DesignTool.MoveBerths"/> tool or <see cref="MoveBerths"/>.</summary>
    public event EventHandler<DesignBerthsMovedEventArgs>? BerthsMoved;

    /// <summary>
    /// Moves berths, all by the same distance, as one step for <see cref="Undo"/>. They keep their ids, names, headings and
    /// sizes, and stay with the pier or land area they belong to. Dividers stay where they are. Raises <see cref="BerthsMoved"/>.
    /// </summary>
    /// <param name="berthIds">The berths to move.</param>
    /// <param name="offset">How far, in plan coordinates (X = world X, Y = world Z).</param>
    /// <param name="leavePier">False (default): a berth on a pier only moves along it. True: also toward and away from it.</param>
    /// <returns>The berths as they now stand; empty when there was nothing to move.</returns>
    /// <exception cref="ArgumentException">The offset is not a finite distance.</exception>
    /// <exception cref="KeyNotFoundException">No berth has one of the ids.</exception>
    /// <exception cref="InvalidOperationException">
    /// A berth would overlap one that stays, lie on a pier or on land, pass the end of its pier or the edge of its land area, or
    /// leave behind another it shares a boat with. Nothing was moved.
    /// </exception>
    /// <example><code>designer.MoveBerths(["A-L01", "A-L02"], marina.GetPier("A")!.Direction * 2.5f);</code></example>
    public IReadOnlyList<Berth> MoveBerths(IEnumerable<string> berthIds, Vector2 offset, bool leavePier = false)
    {
        ArgumentNullException.ThrowIfNull(berthIds);
        if (!float.IsFinite(offset.X) || !float.IsFinite(offset.Y)) throw new ArgumentException(null, nameof(offset));

        var before = berthIds
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(id => Marina.GetBerth(id) ?? throw new KeyNotFoundException(Strings.Format(Strings.ErrorBerthNotFound, id)))
            .ToArray();
        if (before.Length == 0 || offset == Vector2.Zero) return [];
        if (BerthMovePlanner.Problem(Marina, before, offset, leavePier) is { } problem) throw new InvalidOperationException(problem);

        using (BeginUpdate())
        {
            using (Marina.BeginUpdate())
            {
                foreach (var berth in before) Marina.UpdateBerth(berth with { Center = berth.Center + offset });
            }

            var after = before.Select(berth => Marina.GetBerth(berth.Id)!).ToArray();
            RecordStep(
                Strings.Plural("UndoMoveBerths", before.Length, before.Length, before[0].Id),
                before.Select((berth, i) => DesignProperties.Changed(DesignProperties.BerthCenter, berth.Id, berth.Center, after[i].Center)));
            InvalidateOverlay();
            BerthsMoved?.Invoke(this, new DesignBerthsMovedEventArgs(after, offset, BerthMovePlanner.DividersLeft(Marina, before, after)));
            RaiseStateChanged();
            return after;
        }
    }

    /// <summary>The last step on the history, to join a later one to with <see cref="JoinSteps"/>.</summary>
    internal object? LastStep => _history.LastStep;

    /// <summary>Makes the last step one with the one before it, when that is <paramref name="previous"/>.</summary>
    internal void JoinSteps(object previous) => _history.JoinLast(previous);

    /// <summary>An arrow key, for a tool that moves things with them. Returns false to leave it to the camera.</summary>
    internal bool HandleArrow(MarinaKey key, InputModifiers modifiers) => _active && _handler.OnArrow(key, modifiers);
}
