// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Input;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the trail of places: pressing, hovering, keys and the places that are not links.</summary>
public sealed class BreadcrumbTests
{
    /// <summary>The number of times a place is gone back to.</summary>
    private const int Pair = 2;

    /// <summary>The width of a frame that fits a short trail.</summary>
    private const int Wide = 400;

    /// <summary>The place the user is in.</summary>
    private const string Current = "Guide";

    /// <summary>Verifies that pressing a place goes back to it, and that the empty space and the current place do nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Press_GoesBackToAPlace()
    {
        var crumbs = new Breadcrumb { Items = ["Home", "Docs", Current] };
        var column = new Column();
        column.Add(crumbs);
        using var driver = new ElementDriver(column);
        var host = driver.Host;
        var gone = new List<int>();
        using var watch = crumbs.Activated.SubscribeSafe(gone.Add);
        var bounds = crumbs.Bounds;

        ElementBreadcrumbs.Press(host, crumbs, bounds.X + 1);
        ElementBreadcrumbs.Press(host, crumbs, bounds.Right + bounds.Width);
        crumbs.Activate(-1);
        crumbs.Activate(Pair);
        crumbs.IsEnabled = false;
        crumbs.Activate(0);

        await Assert.That(gone.Count).IsEqualTo(1);
        await Assert.That(gone[0]).IsEqualTo(0);
        await Assert.That(crumbs.FocusCrumb).IsEqualTo(0);
    }

    /// <summary>Verifies that hovering lights a link, and not the place the user is in.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Hover_LightsLinksOnly()
    {
        var crumbs = new Breadcrumb { Items = ["Home", "Docs", Current] };
        var column = new Column();
        column.Add(crumbs);
        using var driver = new ElementDriver(column);
        var host = driver.Host;
        var bounds = crumbs.Bounds;

        var lit = ElementBreadcrumbs.Hover(host, crumbs, bounds.X + 1);
        var same = ElementBreadcrumbs.Hover(host, crumbs, bounds.X + 1);
        var away = ElementBreadcrumbs.Hover(host, crumbs, bounds.Right + bounds.Width);
        host.Focus(crumbs);
        driver.Paint();
        var current = BreadcrumbPainter.CrumbBounds(host.Look, bounds, crumbs.Items, crumbs.Items.Count - 1);
        var onCurrent = ElementBreadcrumbs.Hover(host, crumbs, current.X + 1);

        await Assert.That(lit).IsTrue();
        await Assert.That(same).IsFalse();
        await Assert.That(away).IsTrue();
        await Assert.That(onCurrent).IsFalse();
        await Assert.That(crumbs.HoverCrumb).IsEqualTo(-1);
    }

    /// <summary>Verifies that a disabled trail draws, with a lit link, without failing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Draw_Disabled_DrawsEveryPlace()
    {
        IReadOnlyList<string> items = ["Home", Current];
        using var frame = new CpuFrame(Wide, Wide);
        var look = TestLook.For(frame.Shapes);
        var bounds = new Core.Layout.LayoutRect(0, 0, Wide, look.Metrics.ControlHeight);
        using (var pass = frame.Backend.BeginFrame())
        {
            BreadcrumbPainter.Draw(pass, look, bounds, items, 0, 0, ControlState.Disabled | ControlState.Focused);
        }

        await Assert.That(BreadcrumbPainter.CrumbAt(look, bounds, items, 1)).IsEqualTo(0);
    }

    /// <summary>Verifies the keys: the arrows clamp, Home and End jump, Enter goes back, and a trail of one place uses none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Key_MovesAndActivates()
    {
        var crumbs = new Breadcrumb { Items = ["Home", "Docs", "More", Current] };
        var single = new Breadcrumb { Items = ["Only"] };
        var gone = new List<int>();
        using var watch = crumbs.Activated.SubscribeSafe(gone.Add);

        _ = ElementBreadcrumbs.Key(crumbs, Key.End);
        var end = crumbs.FocusCrumb;
        _ = ElementBreadcrumbs.Key(crumbs, Key.Right);
        var clamped = crumbs.FocusCrumb;
        _ = ElementBreadcrumbs.Key(crumbs, Key.Left);
        _ = ElementBreadcrumbs.Key(crumbs, Key.Home);
        _ = ElementBreadcrumbs.Key(crumbs, Key.Left);
        var enter = ElementBreadcrumbs.Key(crumbs, Key.Enter);
        var space = ElementBreadcrumbs.Key(crumbs, Key.Space);
        var other = ElementBreadcrumbs.Key(crumbs, Key.A);
        var none = ElementBreadcrumbs.Key(single, Key.Home);

        await Assert.That(end).IsEqualTo(crumbs.Items.Count - 1 - 1);
        await Assert.That(clamped).IsEqualTo(end);
        await Assert.That(crumbs.FocusCrumb).IsEqualTo(0);
        await Assert.That(enter).IsTrue();
        await Assert.That(space).IsTrue();
        await Assert.That(other).IsFalse();
        await Assert.That(none).IsFalse();
        await Assert.That(gone.Count).IsEqualTo(Pair);
    }
}
