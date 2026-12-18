// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Blocks;

/// <summary>What a block list keeps between frames: its blocks, where they stand, which is current, and the scroll anchor. The helpers beside it do the work.</summary>
[DebuggerDisplay("BlockListContent: {Store.Count} blocks, current {Current}")]
public sealed class BlockListContent : ICanvasContent, IDisposable
{
    /// <summary>Initializes a new instance of the <see cref="BlockListContent"/> class.</summary>
    /// <param name="pane">The canvas that shows the blocks and scrolls them.</param>
    public BlockListContent(Canvas pane)
    {
        ArgumentNullException.ThrowIfNull(pane);
        Pane = pane;
        Store = new(pane.Redraw);
    }

    /// <summary>Gets the canvas that shows the blocks.</summary>
    public Canvas Pane { get; }

    /// <summary>Gets the groups of blocks in hand.</summary>
    public BlockStore Store { get; }

    /// <summary>Gets where the blocks stand.</summary>
    public BlockFlow Flow { get; } = new();

    /// <summary>Gets what screen readers read.</summary>
    public BlockListTree Tree => field ??= new(this);

    /// <summary>Gets the signal of the current block the user moves.</summary>
    public Signal<int> CurrentChanged { get; } = new();

    /// <summary>Gets the signal of the first visible block when the user scrolls.</summary>
    public Signal<int> FirstVisibleChanged { get; } = new();

    /// <summary>Gets the signal of a block the user chooses.</summary>
    public Signal<int> Chosen { get; } = new();

    /// <summary>Gets the groups taken in this frame, kept to avoid a list each frame.</summary>
    public List<int> Arrived { get; } = [];

    /// <summary>Gets the groups let go this frame, kept to avoid a list each frame.</summary>
    public List<int> Evicted { get; } = [];

    /// <summary>Gets or sets how the text is set.</summary>
    public TextTypography Typography { get; set; } = TextTypography.Default;

    /// <summary>Gets or sets how far the blocks other than the current one fade, from 0 to 1.</summary>
    public double Dimming { get; set; }

    /// <summary>Gets the highlights, sorted by block and then start.</summary>
    public TextHighlight[] Highlights { get; private set; } = [];

    /// <summary>Gets or sets the sentence marked as being read, or <see langword="null"/>.</summary>
    public TextHighlight? SentenceHighlight { get; set; }

    /// <summary>Gets or sets the word marked as being read, or <see langword="null"/>.</summary>
    public TextHighlight? WordHighlight { get; set; }

    /// <summary>Gets or sets the colour behind the highlights as 0xAARRGGBB, or 0 for the theme's.</summary>
    public uint HighlightColor { get; set; }

    /// <summary>Gets or sets the colour behind the marked sentence as 0xAARRGGBB, or 0 for the theme's.</summary>
    public uint SentenceHighlightColor { get; set; }

    /// <summary>Gets or sets the colour behind the marked word as 0xAARRGGBB, or 0 for the theme's.</summary>
    public uint WordHighlightColor { get; set; }

    /// <summary>Gets or sets the current block, or -1.</summary>
    public int Current { get; set; } = -1;

    /// <summary>Gets or sets the block at the top of the view, which scrolling keeps in place while others are measured.</summary>
    public int Anchor { get; set; }

    /// <summary>Gets or sets how far into the anchor block the view starts.</summary>
    public double AnchorOffset { get; set; }

    /// <summary>Gets or sets where the view was last put, so a move made by the bar or the wheel is told from one made here.</summary>
    public double ScrolledTo { get; set; }

    /// <summary>Gets or sets the first block last reported.</summary>
    public int Reported { get; set; }

    /// <summary>Gets or sets a value indicating whether the next move of the view was asked for by code, which signals nothing.</summary>
    public bool Programmatic { get; set; }

    /// <summary>Gets or sets what the lines were last set for.</summary>
    public BlockSetting? Laid { get; set; }

    /// <summary>Gets or sets the left edge of the column of text.</summary>
    public double ColumnX { get; set; }

    /// <summary>Gets or sets the width of the column of text.</summary>
    public double ColumnWidth { get; set; }

    /// <summary>Gets or sets the first block on the screen.</summary>
    public int FirstShown { get; set; }

    /// <summary>Gets or sets the last block on the screen.</summary>
    public int LastShown { get; set; }

    /// <summary>Gets or sets a number that changes when what a reader sees changes.</summary>
    public int Version { get; set; }

    /// <summary>Gets or sets the block last clicked, for a double click.</summary>
    public int ClickedBlock { get; set; } = -1;

    /// <summary>Gets or sets when the last click was.</summary>
    public long ClickedAt { get; set; }

    /// <summary>Gets or sets a value indicating whether a press is held.</summary>
    public bool Pressed { get; set; }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Paint(IFramePass pass, in CanvasFrame frame) => BlockListPainter.Paint(this, pass, frame);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Handle(in WindowEvent windowEvent, in LayoutRect bounds) => BlockListInput.Handle(this, windowEvent, bounds);

    /// <inheritdoc/>
    public void Dispose()
    {
        Store.Dispose();
        Tree.Dispose();
        CurrentChanged.OnCompleted();
        CurrentChanged.Dispose();
        FirstVisibleChanged.OnCompleted();
        FirstVisibleChanged.Dispose();
        Chosen.OnCompleted();
        Chosen.Dispose();
    }

    /// <summary>Sets the highlights from the ones the app gave.</summary>
    /// <param name="highlights">The highlights.</param>
    public void SetHighlights(IReadOnlyList<TextHighlight>? highlights) => Highlights = BlockHighlights.Sorted(highlights);
}
