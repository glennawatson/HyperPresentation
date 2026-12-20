// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Shared;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Tiles in rows that fill the view's width, such as page thumbnails or file icons. Only the rows in view are drawn, and a picture's
/// surface is let go when its tile scrolls out of view, so a thousand tiles hold only the memory of the ones shown. The arrows move
/// across and down, and Enter opens the current tile. With <c>isMultiSelect</c> each tile has a check box, so several can be chosen:
/// a click on the box or Space turns a check over, and Shift extends the checks from the last tile turned over.
/// </summary>
[DebuggerDisplay("TileView {Name}: {Tiles.Count} tiles")]
public sealed partial class TileView : IKeyboardElement, IGenerated, IRowView, IAccessibleParts, ITileRows, IEndRows
{
    /// <summary>The rows of tiles a view asks room for when none are asked for.</summary>
    private const int DefaultRows = 3;

    /// <summary>The picture size when none is asked for.</summary>
    private const int DefaultSize = 96;

    /// <summary>Signals each tile the user makes current.</summary>
    private readonly Signal<int> _selectionChanged = new();

    /// <summary>Signals each tile the user opens with Enter.</summary>
    private readonly Signal<int> _activated = new();

    /// <summary>Signals the checked tiles each time the user changes them.</summary>
    private readonly Signal<IReadOnlyList<int>> _checkedChanged = new();

    /// <summary>The current tile.</summary>
    private int _selectedIndex = -1;

    /// <summary>The choice the app made before there was anything to choose, or -1.</summary>
    private int _asked = -1;

    /// <summary>Initializes a new instance of the <see cref="TileView"/> class.</summary>
    public TileView() => VisibleRows = DefaultRows;

    /// <summary>
    /// Gets or sets the tiles. A list of the same length, such as one with a picture that has just arrived, keeps the current tile,
    /// the checks, the scroll and the keyboard; a shorter one drops the checks past its end.
    /// </summary>
    public IReadOnlyList<Tile> Tiles
    {
        get;
        set
        {
            if (!SetLayout(ref field, value ?? []))
            {
                return;
            }

            _ = SetValue(ref _selectedIndex, Math.Min(_selectedIndex, field.Count - 1), nameof(SelectedIndex));
            if (_asked >= 0 && field.Count > 0)
            {
                SelectedIndex = _asked;
            }

            DropChecksFrom(field.Count);
        }
    } = [];

    /// <summary>Gets or sets the side of the square each picture is fitted into, in device pixels.</summary>
    [Range(1, int.MaxValue)]
    public int TileSize
    {
        get;
        set => SetLayout(ref field, Math.Max(1, value));
    } = DefaultSize;

    /// <summary>Gets or sets the current tile, or -1. Setting it from code signals nothing. One set before there are tiles is taken once they arrive.</summary>
    [Range(-1, int.MaxValue)]
    public int SelectedIndex
    {
        get => _selectedIndex;
        set
        {
            _asked = Tiles.Count == 0 ? value : -1;
            RowViewState.SelectionMoved |= SetPaint(ref _selectedIndex, Math.Clamp(value, -1, Tiles.Count - 1));
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether each tile has a check box, so several can be chosen: a click on the box or Space turns
    /// the current tile's check over, and Shift checks the tiles from the last one turned over. The current tile is still
    /// <see cref="SelectedIndex"/>.
    /// </summary>
    public bool IsMultiSelect
    {
        get;
        set => SetLayout(ref field, value);
    }

    /// <summary>Gets or sets the checked tiles, in order. Setting them from code signals nothing.</summary>
    public IReadOnlyList<int> CheckedIndices
    {
        get
        {
            var tiles = new int[CheckedTiles.Count];
            CheckedTiles.CopyTo(tiles);
            Array.Sort(tiles);
            return tiles;
        }

        set
        {
            if (CheckedTiles.SetEquals(value ?? []))
            {
                return;
            }

            CheckedTiles.Clear();
            foreach (var tile in value ?? [])
            {
                _ = tile >= 0 && tile < Tiles.Count && CheckedTiles.Add(tile);
            }

            Invalidate(false);
            ElementState.RaisePropertyChanged(this, nameof(CheckedIndices));
        }
    }

    /// <summary>Gets or sets how many rows before the end <see cref="EndNeared"/> tells; 0 for as many as are in view.</summary>
    [Range(0, int.MaxValue)]
    public int LoadAheadRows
    {
        get;
        set => SetValue(ref field, Math.Max(0, value));
    }

    /// <summary>
    /// Gets a signal of how many items there are, each time the person nears the end of them, so that more can be added before they
    /// get there. It tells once until there are more items or the person moves away.
    /// </summary>
    public IObservable<int> EndNeared => EndWatch.Neared;

    /// <inheritdoc/>
    [System.ComponentModel.Browsable(false)]
    public EndWatch EndWatch { get; } = new();

    /// <summary>Gets the tiles the user makes current.</summary>
    public IObservable<int> SelectedIndexChanged => _selectionChanged;

    /// <summary>Gets the tiles the user opens with Enter.</summary>
    public IObservable<int> Activated => _activated;

    /// <summary>Gets the checked tiles each time the user checks or clears some.</summary>
    public IObservable<IReadOnlyList<int>> CheckedIndicesChanged => _checkedChanged;

    /// <summary>Gets the tile the user last turned the check of, which a range of checks starts from, or -1.</summary>
    public int CheckAnchor { get; private set; } = -1;

    /// <inheritdoc/>
    public int RowCount => (Tiles.Count + Columns - 1) / Columns;

    /// <inheritdoc/>
    public int CurrentRow => _selectedIndex < 0 ? -1 : _selectedIndex / Columns;

    /// <summary>Gets the checked tiles.</summary>
    public HashSet<int> CheckedTiles { get; } = [];

    /// <summary>Gets the surfaces of the pictures in view, by picture.</summary>
    public Dictionary<ImagePixels, IRenderSurface> Surfaces { get; } = [with(ReferenceEqualityComparer.Instance)];

    /// <summary>Gets the pictures drawn in the last frame, so the others' surfaces can be let go.</summary>
    public HashSet<ImagePixels> Drawn { get; } = [with(ReferenceEqualityComparer.Instance)];

    /// <summary>Gets the pictures whose surfaces are being let go, kept to make none while letting them go.</summary>
    public List<ImagePixels> Gone { get; } = [];

    /// <summary>Gets or sets the tiles in a row, found from the view's width; below 1 is taken as 1.</summary>
    [Range(1, int.MaxValue)]
    [System.ComponentModel.Browsable(false)]
    public int Columns
    {
        get;
        set => field = Math.Max(1, value);
    } = 1;

    /// <summary>Gets or sets the tile under the pointer, or -1.</summary>
    [System.ComponentModel.Browsable(false)]
    public int HoverTile { get; set; } = -1;

    /// <summary>Gets or sets the backend the surfaces were made by.</summary>
    /// <remarks>Internal: it is set as a frame is drawn, and a backend set from outside would leave the cached surfaces with the wrong one.</remarks>
    internal IRenderSurfaceFactory? SurfaceMaker { get; set; }

    /// <summary>Makes a tile current as the user would, and signals.</summary>
    /// <param name="index">The tile.</param>
    public void Choose(int index)
    {
        if (!IsEnabled || index < 0 || index >= Tiles.Count || !SetPaint(ref _selectedIndex, index, nameof(SelectedIndex)))
        {
            return;
        }

        _selectionChanged.OnNext(index);
    }

    /// <summary>Gets whether a tile is checked.</summary>
    /// <param name="index">The tile.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsChecked(int index) => CheckedTiles.Contains(index);

    /// <summary>Turns a tile's check over as the user would, and signals the checked tiles.</summary>
    /// <param name="index">The tile.</param>
    public void Toggle(int index)
    {
        if (!CanCheck(index))
        {
            return;
        }

        _ = CheckedTiles.Remove(index) || CheckedTiles.Add(index);
        CheckAnchor = index;
        Invalidate(false);
        ElementState.RaisePropertyChanged(this, nameof(CheckedIndices));
        _checkedChanged.OnNext(CheckedIndices);
    }

    /// <summary>Turns the current tile's check over as the user would with Space.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void ToggleCurrent() => Toggle(_selectedIndex);

    /// <summary>
    /// Checks every tile from one to another, as Shift does, and signals the checked tiles when any was not checked. The first tile
    /// becomes the one the next range starts from.
    /// </summary>
    /// <param name="from">The tile the range starts at.</param>
    /// <param name="to">The tile the range ends at, which may come before the first.</param>
    public void CheckRange(int from, int to)
    {
        if (!CanCheck(from) || !CanCheck(to))
        {
            return;
        }

        CheckAnchor = from;
        var first = Math.Min(from, to);
        var last = Math.Max(from, to);
        var added = false;
        for (var tile = first; tile <= last; tile++)
        {
            added |= CheckedTiles.Add(tile);
        }

        if (!added)
        {
            return;
        }

        Invalidate(false);
        ElementState.RaisePropertyChanged(this, nameof(CheckedIndices));
        _checkedChanged.OnNext(CheckedIndices);
    }

    /// <summary>Opens the current tile as the user would with Enter, and signals.</summary>
    public void Activate()
    {
        if (!IsEnabled || _selectedIndex < 0)
        {
            return;
        }

        _activated.OnNext(_selectedIndex);
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void ChooseRow(int row) => Choose(Math.Min(Tiles.Count - 1, (row * Columns) + Math.Max(0, _selectedIndex % Columns)));

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void ActivateRow() => Activate();

    /// <summary>Gets whether the user can turn a tile's check over now.</summary>
    /// <param name="index">The tile.</param>
    /// <returns><see langword="true"/> when the view is enabled and checkable and the tile is there.</returns>
    private bool CanCheck(int index) => IsEnabled && IsMultiSelect && index >= 0 && index < Tiles.Count;

    /// <summary>Drops the checks of the tiles from an index on, and the anchor when it is one of them.</summary>
    /// <param name="count">The number of tiles now.</param>
    private void DropChecksFrom(int count)
    {
        CheckAnchor = CheckAnchor >= count ? -1 : CheckAnchor;
        if (CheckedTiles.Count == 0)
        {
            return;
        }

        if (CheckedTiles.RemoveWhere(tile => tile >= count) > 0)
        {
            ElementState.RaisePropertyChanged(this, nameof(CheckedIndices));
        }
    }

    /// <inheritdoc/>
    int IAccessibleParts.PartCount => Tiles.Count;

    /// <inheritdoc/>
    AccessibleRole IAccessibleParts.PartRole => AccessibleRole.ListItem;

    /// <inheritdoc/>
    int IAccessibleParts.FocusedPart => _selectedIndex;

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    AccessiblePart IAccessibleParts.DescribePart(ControlLook look, int index) => RowParts.Describe(look, this, index);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    int IAccessibleParts.PartAt(ControlLook look, double x, double y) => ElementRows.TileAt(look, this, x, y);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    bool IAccessibleParts.ChoosePart(ElementHost host, int index) => RowParts.Choose(host, this, index);

    /// <inheritdoc/>
    bool IAccessibleParts.FocusPart(int index)
    {
        if (index < 0 || index >= Tiles.Count)
        {
            return false;
        }

        Choose(index);
        return true;
    }

    /// <summary>Completes the element's change signals once it is disposed.</summary>
    private void Release()
    {
        EndWatch.Dispose();
        _checkedChanged.CompleteAndDispose();
        foreach (var surface in Surfaces.Values)
        {
            surface.Dispose();
        }

        Surfaces.Clear();
        _selectionChanged.CompleteAndDispose();
        _activated.CompleteAndDispose();
    }
}
