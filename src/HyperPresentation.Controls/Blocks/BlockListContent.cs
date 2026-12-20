// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Blocks;

/// <summary>What a block list keeps between frames: its blocks, where they stand, which is current, and the scroll anchor. The helpers beside it do the work.</summary>
[DebuggerDisplay("BlockListContent: {Store.Count} blocks, current {Current}")]
public sealed partial class BlockListContent : ICanvasContent, IDisposable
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

    /// <summary>Gets each block the user makes current.</summary>
    public partial IObservable<int> CurrentChanged { get; }

    /// <summary>Gets the first visible block each time the user scrolls to another.</summary>
    public partial IObservable<int> FirstVisibleChanged { get; }

    /// <summary>Gets each block the user chooses.</summary>
    public partial IObservable<int> Chosen { get; }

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
    public int Current
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }

            field = value;
            Report(nameof(BlockList.Current));
        }
    } = -1;

    /// <summary>Gets or sets the block at the top of the view, which scrolling keeps in place while others are measured.</summary>
    public int Anchor
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }

            field = value;
            Report(nameof(BlockList.FirstVisible));
        }
    }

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
    public bool PointerDown(in PointerInput pointer, in LayoutRect bounds) => BlockListInput.PointerDown(this, pointer, bounds);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool PointerUp(in PointerInput pointer, in LayoutRect bounds) => BlockListInput.PointerUp(this);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool KeyDown(in KeyInput key, in LayoutRect bounds) => BlockListInput.KeyDown(this, key);

    /// <inheritdoc/>
    public void Dispose()
    {
        Store.Dispose();
        Tree.Dispose();
        CompleteObservables();
    }

    /// <summary>Sets the highlights from the ones the app gave.</summary>
    /// <param name="highlights">The highlights.</param>
    public void SetHighlights(IReadOnlyList<TextHighlight>? highlights) => Highlights = BlockHighlights.Sorted(highlights);

    /// <summary>Tells <see cref="CurrentChanged"/> of a block.</summary>
    /// <param name="index">The block.</param>
    /// <remarks>Internal, as are the two below: only the helpers that handle the user's input publish.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void TellCurrent(int index) => _currentChanged.OnNext(index);

    /// <summary>Tells <see cref="FirstVisibleChanged"/> of a block.</summary>
    /// <param name="index">The block.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void TellFirstVisible(int index) => _firstVisibleChanged.OnNext(index);

    /// <summary>Tells <see cref="Chosen"/> of a block.</summary>
    /// <param name="index">The block.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void TellChosen(int index) => _chosen.OnNext(index);

    /// <summary>Reports a change of the block list the canvas is in.</summary>
    /// <param name="propertyName">The name of the property of <see cref="BlockList"/> that changed.</param>
    private void Report(string propertyName)
    {
        if (Pane.Parent is { } list)
        {
            list.ElementState.RaisePropertyChanged(list, propertyName);
        }
    }
}
