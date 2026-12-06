// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the containers and display parts: accordions, cards, icons, titles, and resizing a table's columns.</summary>
public sealed class DisplayTests
{
    /// <summary>The viewport's width.</summary>
    private const int Width = 640;

    /// <summary>The viewport's height.</summary>
    private const int Height = 400;

    /// <summary>How far a column's edge is dragged.</summary>
    private const int Drag = 12;

    /// <summary>The width tolerance.</summary>
    private const double Near = 0.01;

    /// <summary>Verifies that opening a section of an accordion closes the one that was open, signalling it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Accordion_KeepsOneSectionOpen()
    {
        var first = new Expander { Header = "Reading", IsExpanded = true };
        first.Add(new Label { Text = "Line spacing" });
        var second = new Expander { Header = "Sound" };
        second.Add(new Label { Text = "Page turn" });
        var accordion = new Accordion();
        accordion.Add(first);
        accordion.Add(second);
        var closes = new List<bool>();
        using var watch = first.ExpandedChanged.SubscribeSafe(closes.Add);

        second.Toggle();

        await Assert.That(second.IsExpanded).IsTrue();
        await Assert.That(first.IsExpanded).IsFalse();
        await Assert.That(closes).IsEquivalentTo([false]);
    }

    /// <summary>Verifies that a drag on the edge between two headings resizes the columns without sorting, and the total stays the table's width.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TableEdge_ResizesWithoutSorting()
    {
        using var frame = new CpuFrame(Width, Height);
        var table = new Table { Columns = ["Name", "Pages", "Changed"], Rows = [["Guide", "12", "Today"]], Grow = 1 };
        var column = new Column();
        column.Add(table);
        using var host = Host(frame, column);
        var sorts = new List<TableSort>();
        using var watch = table.Sorted.SubscribeSafe(sorts.Add);
        var look = host.Look;
        var header = ElementRows.HeaderBounds(look, table);
        var widths = ElementRows.Widths(look, table);
        var first = widths[0];
        var edge = (int)(header.X + first);
        var y = (int)(header.Y + (header.Height / (1 + 1)));

        _ = ElementInput.Handle(host, new(WindowEventKind.PointerMoved, edge, y, 0, 0));
        var hovered = table.HoverEdge;
        _ = ElementInput.Handle(host, new(WindowEventKind.PointerDown, edge, y, (uint)PointerButtons.Left, 0));
        _ = ElementInput.Handle(host, new(WindowEventKind.PointerMoved, edge + Drag, y, 0, 0));
        _ = ElementInput.Handle(host, new(WindowEventKind.PointerUp, edge + Drag, y, (uint)PointerButtons.Left, 0));
        var after = ElementRows.Widths(look, table);

        await Assert.That(hovered).IsEqualTo(0);
        await Assert.That(after[0]).IsEqualTo(first + Drag).Within(Near);
        await Assert.That(after.Sum()).IsEqualTo(header.Width).Within(Near);
        await Assert.That(sorts).IsEmpty();
        await Assert.That(table.Resizing).IsEqualTo(-1);
    }

    /// <summary>Verifies that a card draws round its content, an icon is read as an image by its description, and a title is a first-level heading.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CardIconAndTitle_DrawAndRead()
    {
        using var frame = new CpuFrame(Width, Height);
        var card = new Card();
        var icon = new Icon { Glyph = GlyphKind.Check, Description = "Done", IsLarge = true };
        card.Add(icon);
        card.Add(new Label { Text = "Recent", Kind = LabelKind.Title });
        var column = new Column();
        column.Add(card);
        using var host = Host(frame, column);
        using var readers = ElementAccessibility.Attach(host);
        using (var pass = frame.Backend.BeginFrame())
        {
            ElementPainter.Paint(pass, host);
        }

        var node = readers.Get(readers.HitTest((int)(icon.Bounds.X + 1), (int)(icon.Bounds.Y + 1)));
        var title = (Label)card.Children[1];
        var titleNode = readers.Get(readers.HitTest((int)(title.Bounds.X + 1), (int)(title.Bounds.Y + 1)));

        await Assert.That(icon.Bounds.Width).IsEqualTo(host.Look.Metrics.IconSize << 1);
        await Assert.That(card.Bounds.Height).IsGreaterThan(icon.Bounds.Height + title.Bounds.Height);
        await Assert.That(node?.Role).IsEqualTo(AccessibleRole.Image);
        await Assert.That(node?.Name).IsEqualTo("Done");
        await Assert.That(titleNode?.Role).IsEqualTo(AccessibleRole.Heading);
    }

    /// <summary>Makes a host.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="content">The content.</param>
    /// <returns>The host.</returns>
    private static ElementHost Host(CpuFrame frame, Element content)
    {
        var host = ElementHost.Attach(content, TestLook.For(frame.Shapes));
        host.Resize(new(0, 0, Width, Height));
        _ = ElementLayout.Update(host);
        return host;
    }
}
