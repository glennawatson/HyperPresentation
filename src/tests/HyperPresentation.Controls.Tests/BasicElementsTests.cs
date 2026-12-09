// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks switches, links, notices, spacers and busy indicators.</summary>
public sealed class BasicElementsTests
{
    /// <summary>The viewport's width.</summary>
    private const int Width = 640;

    /// <summary>The viewport's height.</summary>
    private const int Height = 480;

    /// <summary>Verifies that a switch turns over by click and Space, signals only the user's changes, and reads as a toggle.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Switch_TogglesAndSignals()
    {
        using var frame = new CpuFrame(Width, Height);
        var toggle = new Switch { Text = "Sounds" };
        using var host = Host(frame, toggle);
        using var readers = ElementAccessibility.Attach(host);
        var changes = new List<bool>();
        using var watch = toggle.Toggled.SubscribeSafe(changes.Add);

        Click(host, toggle.Bounds);
        host.Focus(toggle);
        _ = Press(host, Key.Space);
        toggle.IsOn = true;
        var node = readers.Get(readers.FocusedId)!;

        await Assert.That(changes).IsEquivalentTo([true, false]);
        await Assert.That(node.Role).IsEqualTo(AccessibleRole.ToggleButton);
        await Assert.That((node.States & AccessibleStates.Checked) != 0).IsTrue();
    }

    /// <summary>Verifies that a link signals on a click and on Enter.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Link_SignalsOnClickAndEnter()
    {
        using var frame = new CpuFrame(Width, Height);
        var link = new Link { Text = "Learn more" };
        using var host = Host(frame, link);
        var clicks = 0;
        using var watch = link.Clicked.SubscribeSafe(_ => clicks++);

        Click(host, link.Bounds);
        host.Focus(link);
        _ = Press(host, Key.Enter);

        await Assert.That(clicks).IsEqualTo(1 + 1);
    }

    /// <summary>Verifies that a notice's close button hides it and signals, and a click elsewhere on it does not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task InfoBar_ClosesFromItsButton()
    {
        using var frame = new CpuFrame(Width, Height);
        var info = new InfoBar { Title = "Saved", Message = "Done." };
        using var host = Host(frame, info);
        var closed = 0;
        using var watch = info.Closed.SubscribeSafe(_ => closed++);

        Click(host, info.Bounds with { Width = info.Bounds.Height });
        var stillShown = info.IsVisible;
        Click(host, Painting.InfoBarPainter.CloseBounds(host.Look, info.Bounds));

        await Assert.That(stillShown).IsTrue();
        await Assert.That(info.IsVisible).IsFalse();
        await Assert.That(closed).IsEqualTo(1);
    }

    /// <summary>Verifies that a spacer pushes the buttons after it to the end of a row.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Spacer_PushesToTheEnd()
    {
        using var frame = new CpuFrame(Width, Height);
        var ok = new Button { Text = "OK" };
        var row = new Row();
        row.Add(new Spacer());
        row.Add(ok);
        using var host = Host(frame, row);

        await Assert.That(ok.Bounds.Right).IsEqualTo(Width);
    }

    /// <summary>Verifies that an active busy indicator asks for more frames unless motion is reduced.</summary>
    /// <param name="reduce">Whether motion is reduced.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Busy_AnimatesUnlessReduced(bool reduce)
    {
        using var frame = new CpuFrame(Width, Height);
        var busy = new BusyIndicator();
        var column = new Column();
        column.Add(busy);
        using var host = ElementHost.Attach(column, TestLook.For(frame.Shapes) with { ReduceMotion = reduce });
        host.Resize(new(0, 0, Width, Height));
        using (var pass = frame.Backend.BeginFrame())
        {
            ElementPainter.Paint(pass, host);
        }

        await Assert.That(host.IsAnimating).IsEqualTo(!reduce);
    }

    /// <summary>Draws every element in the soft schemes, light and dark.</summary>
    /// <param name="dark">Whether to draw the dark scheme.</param>
    /// <param name="cancellationToken">Cancels saving the picture.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Gallery_DrawsEveryElement(bool dark, CancellationToken cancellationToken)
    {
        using var frame = new CpuFrame(Width + Width, Height + Height);
        using var host = await ElementsGallery.DrawAsync(frame, SoftPalettes.For(dark), dark ? "elements-dark.png" : "elements-light.png", cancellationToken);

        await Assert.That(host.Content.Bounds.Width).IsGreaterThan(0);
    }

    /// <summary>Makes a host over one element in a column and lays it out.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="element">The element.</param>
    /// <returns>The host.</returns>
    private static ElementHost Host(CpuFrame frame, Element element)
    {
        var column = new Column();
        column.Add(element);
        var host = ElementHost.Attach(column, TestLook.For(frame.Shapes));
        host.Resize(new(0, 0, Width, Height));
        _ = ElementLayout.Update(host);
        return host;
    }

    /// <summary>Clicks the middle of a box.</summary>
    /// <param name="host">The host.</param>
    /// <param name="bounds">The box.</param>
    private static void Click(ElementHost host, in LayoutRect bounds)
    {
        var x = (int)(bounds.X + (bounds.Width / (1 + 1)));
        var y = (int)(bounds.Y + (bounds.Height / (1 + 1)));
        _ = ElementInput.Handle(host, new(WindowEventKind.PointerDown, x, y, (uint)PointerButtons.Left, 0));
        _ = ElementInput.Handle(host, new(WindowEventKind.PointerUp, x, y, (uint)PointerButtons.Left, 0));
    }

    /// <summary>Presses a key.</summary>
    /// <param name="host">The host.</param>
    /// <param name="key">The key.</param>
    /// <returns>Whether it was used.</returns>
    private static bool Press(ElementHost host, Key key) => ElementInput.Handle(host, new(WindowEventKind.KeyDown, 0, 0, (uint)key, 0));
}
