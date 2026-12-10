// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Declarative;
using HyperPresentation.Core.Rendering;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Tiles in rows that fill the view's width, such as page thumbnails or file icons. Only the rows in view are drawn, and a picture's
/// surface is let go when its tile scrolls out of view, so a thousand tiles hold only the memory of the ones shown. The arrows move
/// across and down, and Enter opens the current tile.
/// </summary>
[GeneratedElement(ElementShape.Rows)]
[DebuggerDisplay("TileView {Name}: {Tiles.Count} tiles")]
public sealed partial class TileView
{
    /// <summary>The rows of tiles a view asks room for when none are asked for.</summary>
    private const int DefaultRows = 3;

    /// <summary>The picture size when none is asked for.</summary>
    private const int DefaultSize = 96;

    /// <summary>Signals each tile the user makes current.</summary>
    private readonly Signal<int> _selectionChanged = new();

    /// <summary>Signals each tile the user opens with Enter.</summary>
    private readonly Signal<int> _activated = new();

    /// <summary>The current tile.</summary>
    private int _selectedIndex = -1;

    /// <summary>Initializes a new instance of the <see cref="TileView"/> class.</summary>
    public TileView() => VisibleRows = DefaultRows;

    /// <summary>Gets or sets the tiles.</summary>
    public IReadOnlyList<Tile> Tiles
    {
        get;
        set
        {
            if (SetLayout(ref field, value ?? []))
            {
                _selectedIndex = Math.Min(_selectedIndex, field.Count - 1);
            }
        }
    } = [];

    /// <summary>Gets or sets the side of the square each picture is fitted into, in device pixels.</summary>
    public int TileSize
    {
        get;
        set => SetLayout(ref field, Math.Max(1, value));
    } = DefaultSize;

    /// <summary>Gets or sets the current tile, or -1. Setting it from code signals nothing.</summary>
    [UserChanges(nameof(SelectionChanged))]
    public int SelectedIndex
    {
        get => _selectedIndex;
        set => SetPaint(ref _selectedIndex, Math.Clamp(value, -1, Tiles.Count - 1));
    }

    /// <summary>Gets the tiles the user makes current.</summary>
    public IObservable<int> SelectionChanged => _selectionChanged;

    /// <summary>Gets the tiles the user opens with Enter.</summary>
    public IObservable<int> Activated => _activated;

    /// <inheritdoc/>
    public int RowCount => (Tiles.Count + Columns - 1) / Columns;

    /// <inheritdoc/>
    public int CurrentRow => _selectedIndex < 0 ? -1 : _selectedIndex / Columns;

    /// <summary>Gets or sets the tiles in a row, found from the view's width.</summary>
    internal int Columns { get; set; } = 1;

    /// <summary>Gets or sets the tile under the pointer, or -1.</summary>
    internal int HoverTile { get; set; } = -1;

    /// <summary>Gets the surfaces of the pictures in view, by picture.</summary>
    internal Dictionary<ImagePixels, IRenderSurface> Surfaces { get; } = [with(ReferenceEqualityComparer.Instance)];

    /// <summary>Gets the pictures drawn in the last frame, so the others' surfaces can be let go.</summary>
    internal HashSet<ImagePixels> Drawn { get; } = [with(ReferenceEqualityComparer.Instance)];

    /// <summary>Gets the pictures whose surfaces are being let go, kept to make none while letting them go.</summary>
    internal List<ImagePixels> Gone { get; } = [];

    /// <summary>Gets or sets the backend the surfaces were made by.</summary>
    internal IRenderSurfaceFactory? SurfaceMaker { get; set; }

    /// <summary>Makes a tile current as the user would, and signals.</summary>
    /// <param name="index">The tile.</param>
    public void Choose(int index)
    {
        if (!IsEnabled || index < 0 || index >= Tiles.Count || !SetPaint(ref _selectedIndex, index))
        {
            return;
        }

        _selectionChanged.OnNext(index);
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

    /// <summary>Completes the element's change signals once it is disposed.</summary>
    private void Release()
    {
        foreach (var surface in Surfaces.Values)
        {
            surface.Dispose();
        }

        Surfaces.Clear();
        _selectionChanged.OnCompleted();
        _selectionChanged.Dispose();
        _activated.OnCompleted();
        _activated.Dispose();
    }
}
