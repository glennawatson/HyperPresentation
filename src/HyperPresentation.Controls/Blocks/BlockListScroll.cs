// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Blocks;

/// <summary>Keeps a block list's blocks measured and its view in place: measuring what arrives, holding the view on its anchor, and asking for the groups near the screen.</summary>
public static class BlockListScroll
{
    /// <summary>How far apart two heights can be and still count as the same.</summary>
    private const double Tolerance = 0.5;

    /// <summary>Brings the list up to date before it is drawn.</summary>
    /// <param name="content">The list.</param>
    /// <param name="look">The look.</param>
    /// <param name="view">The part of the canvas the blocks are shown in.</param>
    public static void Sync(BlockListContent content, ControlLook look, in LayoutRect view)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(look);
        Update(content);
        Measure(content, look, view);
        Place(content, look);
        Load(content, view);
    }

    /// <summary>Takes in what a changing source has reported, keeping the view and the current block within the blocks there are.</summary>
    /// <param name="content">The list.</param>
    public static void Update(BlockListContent content)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (!content.Store.TryTakeChange(ElementChanges.LoggerOf(content.Pane), out var change))
        {
            return;
        }

        content.Flow.Resize(change.Count, change.First);
        content.Current = Math.Min(content.Current, change.Count - 1);
        if (content.Anchor >= change.Count)
        {
            content.Anchor = Math.Max(0, change.Count - 1);
            content.AnchorOffset = 0;
            content.Programmatic = true;
        }

        content.Version++;
        content.Pane.Redraw();
    }

    /// <summary>Changes the source, and starts the list again from its top.</summary>
    /// <param name="content">The list.</param>
    /// <param name="source">The new source, or <see langword="null"/>.</param>
    public static void SetSource(BlockListContent content, IBlockSource? source)
    {
        ArgumentNullException.ThrowIfNull(content);
        content.Store.Reset(source);
        content.Flow.Reset(content.Store.Count);
        content.Laid = null;
        content.Current = -1;
        content.Anchor = 0;
        content.AnchorOffset = 0;
        content.Reported = 0;
        content.Programmatic = true;
        content.Version++;
        content.Pane.Redraw();
    }

    /// <summary>Puts a block at the top of the view, as code asks for it, which signals nothing.</summary>
    /// <param name="content">The list.</param>
    /// <param name="index">The block; one out of range is brought into range.</param>
    public static void ScrollTo(BlockListContent content, int index)
    {
        ArgumentNullException.ThrowIfNull(content);
        Update(content);
        content.Anchor = Math.Clamp(index, 0, Math.Max(0, content.Store.Count - 1));
        content.AnchorOffset = 0;
        content.Programmatic = true;
        content.ScrolledTo = content.Pane.Scroll.Y;
        content.Pane.Redraw();
    }

    /// <summary>Scrolls just far enough to show a block, from where the view is now.</summary>
    /// <param name="content">The list.</param>
    /// <param name="index">The block.</param>
    public static void Reveal(BlockListContent content, int index)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (index < 0 || index >= content.Flow.Count)
        {
            return;
        }

        var flow = content.Flow;
        var y = content.Pane.Scroll.Y;
        var top = flow.TopOf(index);
        var bottom = top + flow.HeightOf(index);
        var height = content.Pane.Scroll.Viewport.Height;
        if (top < y)
        {
            AnchorAt(content, top);
        }
        else if (bottom > y + height)
        {
            AnchorAt(content, Math.Min(top, bottom - height));
        }

        content.ScrolledTo = content.Pane.Scroll.Y;
        content.Pane.Redraw();
    }

    /// <summary>Scrolls by screens of the view, as the user's own scroll does: the first visible block is signalled.</summary>
    /// <param name="content">The list.</param>
    /// <param name="screens">How many screens; negative to go back.</param>
    public static void ScrollByScreens(BlockListContent content, double screens)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (!double.IsFinite(screens))
        {
            return;
        }

        var scroll = content.Pane.Scroll;
        var farthest = Math.Max(0, scroll.Extent.Height - scroll.Viewport.Height);
        content.Pane.ScrollTo(0, Math.Clamp(scroll.Y + (screens * scroll.Viewport.Height), 0, farthest));
        content.Pane.Redraw();
    }

    /// <summary>Takes the block at a distance from the top as the anchor.</summary>
    /// <param name="content">The list.</param>
    /// <param name="y">The distance from the top.</param>
    public static void AnchorAt(BlockListContent content, double y)
    {
        ArgumentNullException.ThrowIfNull(content);
        content.Anchor = Math.Max(0, content.Flow.IndexAt(y));
        content.AnchorOffset = y - content.Flow.TopOf(content.Anchor);
    }

    /// <summary>Works out the column of text, sets again every block when what they were set for changed, and sets the blocks that arrived.</summary>
    /// <param name="content">The list.</param>
    /// <param name="look">The look.</param>
    /// <param name="view">The part of the canvas the blocks are shown in.</param>
    private static void Measure(BlockListContent content, ControlLook look, in LayoutRect view)
    {
        var margin = look.Metrics.Padding + look.Metrics.Padding;
        var room = Math.Max(0, view.Width - margin - margin);
        var column = BlockTypesetter.ColumnWidth(look, content.Typography, room);
        content.ColumnWidth = column;
        content.ColumnX = view.X + margin + ((room - column) / Divisors.Half);
        var setting = new BlockSetting(content.Typography, column, look.Metrics.TextSize);
        if (content.Laid != setting)
        {
            content.Laid = setting;
            content.Flow.Forget();
            foreach (var group in content.Store.Loaded.Keys)
            {
                MeasureGroup(content, look, group);
            }
        }

        content.Store.Drain(content.Arrived, ElementChanges.LoggerOf(content.Pane));
        foreach (var group in content.Arrived)
        {
            MeasureGroup(content, look, group);
        }

        content.Arrived.Clear();
    }

    /// <summary>Sets the blocks of a loaded group.</summary>
    /// <param name="content">The list.</param>
    /// <param name="look">The look.</param>
    /// <param name="group">The group.</param>
    private static void MeasureGroup(BlockListContent content, ControlLook look, int group)
    {
        var blocks = content.Store.Loaded[group];
        var first = group * content.Store.GroupSize;
        for (var i = 0; i < blocks.Length && first + i < content.Flow.Count; i++)
        {
            content.Flow.Measure(look, content.Typography, content.ColumnWidth, first + i, blocks[i]);
        }

        content.Version++;
    }

    /// <summary>Holds the view on its anchor while heights change, follows a move by the bar or the wheel, and reports the first block.</summary>
    /// <param name="content">The list.</param>
    /// <param name="look">The look.</param>
    private static void Place(BlockListContent content, ControlLook look)
    {
        var pane = content.Pane;
        var flow = content.Flow;
        _ = flow.Rebuild(look, content.Typography);
        if (Math.Abs(pane.Scroll.Y - content.ScrolledTo) > Tolerance)
        {
            AnchorAt(content, pane.Scroll.Y);
        }

        if (!pane.HasScrollExtent || Math.Abs(pane.Scroll.Extent.Height - flow.Total) > Tolerance)
        {
            pane.SetScrollExtent(new(0, flow.Total));
        }

        _ = ElementCanvasScrolling.MoveTo(pane, 0, flow.TopOf(content.Anchor) + content.AnchorOffset);
        content.ScrolledTo = pane.Scroll.Y;
        AnchorAt(content, content.ScrolledTo);
        Report(content);
    }

    /// <summary>Tells the first visible block when the user moved it; a move asked for by code is only remembered.</summary>
    /// <param name="content">The list.</param>
    private static void Report(BlockListContent content)
    {
        if (content.Anchor != content.Reported)
        {
            content.Reported = content.Anchor;
            if (!content.Programmatic)
            {
                content.FirstVisibleChanged.OnNext(content.Anchor);
            }
        }

        content.Programmatic = false;
    }

    /// <summary>Notes which blocks are on the screen and asks for the groups near them.</summary>
    /// <param name="content">The list.</param>
    /// <param name="view">The part of the canvas the blocks are shown in.</param>
    private static void Load(BlockListContent content, in LayoutRect view)
    {
        var y = content.Pane.Scroll.Y;
        content.FirstShown = content.Flow.IndexAt(y);
        content.LastShown = content.Flow.IndexAt(y + view.Height);
        if (content.FirstShown < 0)
        {
            return;
        }

        content.Store.Want(content.FirstShown, content.LastShown, content.Evicted);
        foreach (var group in content.Evicted)
        {
            Drop(content, group);
        }

        content.Evicted.Clear();
    }

    /// <summary>Lets go of the lines of a group that was let go.</summary>
    /// <param name="content">The list.</param>
    /// <param name="group">The group.</param>
    private static void Drop(BlockListContent content, int group)
    {
        var first = group * content.Store.GroupSize;
        var last = Math.Min(first + content.Store.GroupSize, content.Flow.Count);
        for (var i = first; i < last; i++)
        {
            content.Flow.Drop(i);
        }
    }
}
