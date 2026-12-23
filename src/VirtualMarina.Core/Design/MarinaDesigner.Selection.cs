using VirtualMarina.Core.Domain;

namespace VirtualMarina.Core.Design;

/// <summary>The pier or land area selected in the designer. Berths are selected in the marina itself.</summary>
public sealed partial class MarinaDesigner
{
    private string? _selectedPierId;
    private string? _selectedLandAreaId;

    /// <summary>
    /// The pier selected with <see cref="DesignTool.SelectArea"/>, <see cref="DesignTool.MoveBerths"/> or <see cref="SelectPier"/>,
    /// or null. One pier or land area is selected at a time, and never together with berths. <see cref="StateChanged"/> is
    /// raised when it changes.
    /// </summary>
    public Pier? SelectedPier => _selectedPierId is { } id ? Marina.GetPier(id) : null;

    /// <summary>
    /// The land area selected with <see cref="DesignTool.SelectArea"/> or <see cref="SelectLandArea"/>, or null. While
    /// <see cref="DesignTool.SelectArea"/> is in hand its corners are shown, to be dragged, added and removed.
    /// </summary>
    public LandArea? SelectedLandArea => _selectedLandAreaId is { } id ? Marina.GetLandArea(id) : null;

    /// <summary>Selects a pier, in place of whatever was selected. Returns false when there is no such pier.</summary>
    /// <param name="pierId">The pier.</param>
    public bool SelectPier(string pierId)
    {
        ArgumentNullException.ThrowIfNull(pierId);
        if (Marina.GetPier(pierId) is not { } pier) return false;
        SelectElement(pier.Id, null);
        return true;
    }

    /// <summary>Selects a land area, in place of whatever was selected. Returns false when there is no such land area.</summary>
    /// <param name="landAreaId">The land area.</param>
    public bool SelectLandArea(string landAreaId)
    {
        ArgumentNullException.ThrowIfNull(landAreaId);
        if (Marina.GetLandArea(landAreaId) is not { } land) return false;
        SelectElement(null, land.Id);
        return true;
    }

    /// <summary>
    /// Leaves no pier or land area selected. The berths selected in the marina stay so. Returns false when there was none.
    /// </summary>
    public bool ClearElementSelection()
    {
        if (!HasSelectedElement) return false;
        SelectElement(null, null);
        return true;
    }

    /// <summary>True while a pier or land area is selected.</summary>
    internal bool HasSelectedElement => _selectedPierId is not null || _selectedLandAreaId is not null;

    /// <summary>The pier has another id now, and stays selected under it.</summary>
    internal void FollowPierId(string from, string to)
    {
        if (string.Equals(_selectedPierId, from, StringComparison.OrdinalIgnoreCase)) _selectedPierId = to;
    }

    /// <summary>Lets go of a selected element that is no longer in the marina.</summary>
    private void DropMissingSelection()
    {
        if (HasSelectedElement && SelectedPier is null && SelectedLandArea is null) ClearElementSelection();
    }

    private void SelectElement(string? pierId, string? landAreaId)
    {
        if (_selectedPierId == pierId && _selectedLandAreaId == landAreaId) return;
        using (BeginUpdate())
        {
            _selectedPierId = pierId;
            _selectedLandAreaId = landAreaId;
            if (HasSelectedElement) Marina.ClearSelection();
            InvalidateOverlay();
            RaiseStateChanged();
        }
    }

    /// <summary>Outlines the selected pier or land area.</summary>
    private void AppendSelection(DesignOverlay overlay)
    {
        if (SelectedPier is { } pier)
        {
            var around = pier.Bounds with { Size = pier.Bounds.Size + new System.Numerics.Vector2(overlay.LineWidth) };
            overlay.Outline(around.GetCorners(), pier.DeckHeight + 0.15f, OverlayColors.SelectionBox);
        }
        else if (SelectedLandArea is { } land)
        {
            overlay.Outline(land.Points, land.Height + 0.08f, OverlayColors.SelectionBox);
        }
    }
}
