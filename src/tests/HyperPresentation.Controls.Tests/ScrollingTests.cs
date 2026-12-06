// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks lists and scrolled views: choosing, scrolling, and keeping the keyboard's place in view.</summary>
public sealed class ScrollingTests
{
    /// <summary>The viewport's side.</summary>
    private const int Side = 400;

    /// <summary>The items of a long list.</summary>
    private const int ManyItems = 100_000;

    /// <summary>The fields of a long form.</summary>
    private const int Fields = 30;

    /// <summary>Verifies that a list of a hundred thousand items is laid out and drawn, and End chooses and shows the last row.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LongList_EndShowsTheLastRow()
    {
        using var frame = new CpuFrame(Side, Side);
        var list = new ListView { Items = Numbered(ManyItems) };
        var column = new Column();
        column.Add(list);
        using var host = Host(frame, column);
        var chosen = new List<int>();
        using var watch = list.SelectionChanged.SubscribeSafe(chosen.Add);
        host.Focus(list);

        _ = Press(host, Key.End, KeyModifiers.None);
        Paint(frame, host);

        await Assert.That(list.SelectedIndex).IsEqualTo(ManyItems - 1);
        await Assert.That(chosen).IsEquivalentTo([ManyItems - 1]);
        await Assert.That(list.Scroll).IsGreaterThan(0);
    }

    /// <summary>Verifies that the wheel scrolls a list and a press chooses the row under it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Wheel_ScrollsAndPressChooses()
    {
        using var frame = new CpuFrame(Side, Side);
        var list = new ListView { Items = Numbered(Fields) };
        var column = new Column();
        column.Add(list);
        using var host = Host(frame, column);
        var x = (int)(list.Bounds.X + (list.Bounds.Width / (1 + 1)));
        var y = (int)(list.Bounds.Y + host.Look.Metrics.RowHeight + (host.Look.Metrics.RowHeight >> 1));

        _ = ElementInput.Handle(host, new(WindowEventKind.PointerMoved, x, y, 0, 0));
        _ = ElementInput.Handle(host, new(WindowEventKind.Scrolled, 0, -WindowEvent.ScrollNotch, 0, 0));
        var scrolled = list.Scroll;
        _ = ElementInput.Handle(host, new(WindowEventKind.PointerDown, x, y, (uint)PointerButtons.Left, 0));

        await Assert.That(scrolled).IsGreaterThan(0);
        await Assert.That(list.SelectedIndex).IsGreaterThan(1);
    }

    /// <summary>Verifies that tabbing to a field below a scrolled view's edge scrolls it into view.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Tab_ScrollsTheFieldIntoView()
    {
        using var frame = new CpuFrame(Side, Side);
        var scroll = new ScrollView { Grow = 1 };
        for (var i = 0; i < Fields; i++)
        {
            scroll.Add(new TextField { Placeholder = $"Field {i}" });
        }

        var column = new Column();
        column.Add(scroll);
        using var host = Host(frame, column);
        var last = scroll.Children[^1];

        _ = Press(host, Key.Tab, KeyModifiers.Shift);
        _ = ElementLayout.Update(host);

        await Assert.That(host.Focused).IsEqualTo(last);
        await Assert.That(scroll.Scroll).IsGreaterThan(0);
        await Assert.That(last.Bounds.Bottom).IsLessThanOrEqualTo(scroll.Bounds.Bottom + 1);
    }

    /// <summary>Makes numbered items.</summary>
    /// <param name="count">The count.</param>
    /// <returns>The items.</returns>
    private static string[] Numbered(int count)
    {
        var items = new string[count];
        for (var i = 0; i < count; i++)
        {
            items[i] = $"Item {i}";
        }

        return items;
    }

    /// <summary>Makes a host over a tree and lays it out.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="content">The tree.</param>
    /// <returns>The host.</returns>
    private static ElementHost Host(CpuFrame frame, Element content)
    {
        var host = ElementHost.Attach(content, TestLook.For(frame.Shapes));
        host.Resize(new(0, 0, Side, Side));
        _ = ElementLayout.Update(host);
        return host;
    }

    /// <summary>Draws a frame.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="host">The host.</param>
    private static void Paint(CpuFrame frame, ElementHost host)
    {
        using var pass = frame.Backend.BeginFrame();
        ElementPainter.Paint(pass, host);
    }

    /// <summary>Presses a key with modifiers.</summary>
    /// <param name="host">The host.</param>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers.</param>
    /// <returns>Whether it was used.</returns>
    private static bool Press(ElementHost host, Key key, KeyModifiers held) =>
        ElementInput.Handle(host, new(WindowEventKind.KeyDown, 0, 0, (uint)key, (uint)held));
}
