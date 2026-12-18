// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Blocks;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Tests;

/// <summary>A block list in a window of its own, settled after its groups load, with helpers to find where its blocks are drawn.</summary>
internal sealed class BlockListFixture : IDisposable
{
    /// <summary>The width of the window.</summary>
    internal const int Width = 420;

    /// <summary>The height of the window.</summary>
    internal const int Height = 300;

    /// <summary>The frames drawn to let loaded groups arrive and the view settle.</summary>
    private const int Settling = 4;

    /// <summary>Initializes a new instance of the <see cref="BlockListFixture"/> class with sample blocks.</summary>
    /// <param name="count">The number of blocks.</param>
    /// <param name="groupSize">How many blocks a group holds.</param>
    internal BlockListFixture(int count, int groupSize)
        : this(new BlockList { Source = BlockSamples.Source(count, groupSize) })
    {
    }

    /// <summary>Initializes a new instance of the <see cref="BlockListFixture"/> class.</summary>
    /// <param name="list">The list.</param>
    internal BlockListFixture(BlockList list)
    {
        List = list;
        Driver = new(list, Width, Height);
        Pane = (Canvas)list.Children[0];
        Settle();
    }

    /// <summary>Gets the list.</summary>
    internal BlockList List { get; }

    /// <summary>Gets the window.</summary>
    internal ElementDriver Driver { get; }

    /// <summary>Gets the canvas inside the list that shows the blocks.</summary>
    internal Canvas Pane { get; }

    /// <summary>Gets what the list keeps between frames.</summary>
    internal BlockListContent Content => (BlockListContent)Pane.Content!;

    /// <summary>Gets the part of the canvas the blocks are shown in.</summary>
    internal LayoutRect View => ElementCanvasScrolling.VisibleBox(Pane);

    /// <inheritdoc/>
    public void Dispose() => Driver.Dispose();

    /// <summary>Draws frames until the groups the list asked for have arrived and been measured.</summary>
    internal void Settle()
    {
        for (var i = 0; i < Settling; i++)
        {
            Driver.Paint();
        }
    }

    /// <summary>Gets the box a block fills on the screen, whatever of it is in view.</summary>
    /// <param name="index">The block.</param>
    /// <returns>The box.</returns>
    internal LayoutRect BoxOf(int index)
    {
        var view = View;
        var flow = Content.Flow;
        return new(Content.ColumnX, view.Y + flow.TopOf(index) - Pane.Scroll.Y, Content.ColumnWidth, flow.HeightOf(index));
    }

    /// <summary>Clicks the middle of a block.</summary>
    /// <param name="index">The block.</param>
    internal void ClickBlock(int index)
    {
        var box = BoxOf(index);
        Driver.ClickAt(box.X + (box.Width / (1 + 1)), box.Y + (box.Height / (1 + 1)));
    }

    /// <summary>Gets whether any pixel of a box is a colour.</summary>
    /// <param name="box">The box.</param>
    /// <param name="colour">The colour as 0xAARRGGBB.</param>
    /// <returns><see langword="true"/> when one is.</returns>
    internal bool Has(in LayoutRect box, uint colour)
    {
        var view = View;
        var bottom = (int)Math.Min(box.Bottom, view.Bottom);
        for (var y = (int)Math.Max(box.Y, view.Y); y < bottom; y++)
        {
            for (var x = (int)box.X; x < (int)box.Right; x++)
            {
                if (Driver.Frame.Pixel(x, y) == colour)
                {
                    return true;
                }
            }
        }

        return false;
    }
}
