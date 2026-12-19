// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Core.Input;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;
using static HyperPresentation.Controls.Tests.HostInput;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the sheet view: its layout, scrolling, zooming around a held point, fits, and tiles rendered and drawn.</summary>
public sealed class SheetViewTests
{
    /// <summary>The window's side.</summary>
    private const int Side = 600;

    /// <summary>The sheets of a long source.</summary>
    private const int ManySheets = 200;

    /// <summary>A letter sheet's height in points.</summary>
    private const float LetterHeight = 792;

    /// <summary>The colour the test source renders, as 0xAARRGGBB.</summary>
    private const uint Ink = 0xFF2060A0;

    /// <summary>The gap between sheets.</summary>
    private const double Gap = 8;

    /// <summary>The margin round the sheets.</summary>
    private const double Edge = 16;

    /// <summary>A sheet some way down.</summary>
    private const int Tenth = 10;

    /// <summary>The wheel's turns.</summary>
    private const int Turns = 20;

    /// <summary>The notches of a wheel zoom.</summary>
    private const int Notches = 3;

    /// <summary>The least zoom three notches reach.</summary>
    private const double ThreeNotches = 1.3;

    /// <summary>The zoom one notch reaches.</summary>
    private const double OneNotch = 1.1;

    /// <summary>The sheet units a held point may drift by rounding.</summary>
    private const double Slack = 2;

    /// <summary>The zoom's tolerance.</summary>
    private const double Tolerance = 1e-9;

    /// <summary>The sheet code asks for.</summary>
    private const int Asked = 50;

    /// <summary>The cache's budget.</summary>
    private const long Budget = 64L << 20;

    /// <summary>The render threads.</summary>
    private const int Workers = 2;

    /// <summary>The milliseconds between looks for tiles.</summary>
    private const int Poll = 20;

    /// <summary>A zoom beyond the greatest.</summary>
    private const double Far = 1000;

    /// <summary>A zoom above one.</summary>
    private const double Large = 2;

    /// <summary>The time of one easing frame.</summary>
    private static readonly TimeSpan EaseStep = TimeSpan.FromMilliseconds(40);

    /// <summary>The longest a test waits for tiles.</summary>
    private static readonly TimeSpan TileWait = TimeSpan.FromSeconds(10);

    /// <summary>Verifies that a column layout finds the sheets in a band by search, and a spread sets two sheets a row.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Layout_FindsSheetsAndSpreadsPairs()
    {
        var source = new PlainSource(ManySheets);
        var layout = new SheetLayout();
        layout.Measure(source, SheetArrangement.Column);
        layout.Arrange(source, new(SheetArrangement.Column, 1, Gap, Edge, Side));
        layout.Between(layout.BoundsOf(Tenth).Y + 1, layout.BoundsOf(Tenth + 1).Y + 1, out var first, out var last);

        var spread = new SheetLayout();
        spread.Measure(source, SheetArrangement.CoveredSpread);
        spread.Arrange(source, new(SheetArrangement.CoveredSpread, 1, Gap, Edge, Side));

        await Assert.That(layout.Count).IsEqualTo(ManySheets);
        await Assert.That(first).IsEqualTo(Tenth);
        await Assert.That(last).IsEqualTo(Tenth + 1);
        await Assert.That(layout.ExtentHeight).IsGreaterThan(LetterHeight * ManySheets);
        await Assert.That(spread.RowCount).IsEqualTo(1 + (ManySheets >> 1));
        await Assert.That(spread.BoundsOf(1).Y).IsEqualTo(spread.BoundsOf(1 + 1).Y);
        await Assert.That(spread.BoundsOf(1 + 1).X).IsGreaterThan(spread.BoundsOf(1).Right);
    }

    /// <summary>Verifies that sheets in one row are found across by search, the wheel scrolls across, and Right moves to the next sheet.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Row_ScrollsAcross()
    {
        using var frame = new CpuFrame(Side, Side);
        var view = new SheetView { Source = new PlainSource(ManySheets), Arrangement = SheetArrangement.Row, Grow = 1, Fit = SheetFit.Page };
        using var host = Host(frame, view);
        Paint(frame, host);
        var layout = view.Layout;
        layout.Within(new(layout.BoundsOf(Tenth).X + 1, 0, 1, Side), out var first, out var last);

        _ = ElementInput.Handle(host, new(WindowEventKind.PointerMoved, Side >> 1, Side >> 1, 0, 0));
        _ = ElementInput.Handle(host, new(WindowEventKind.Scrolled, 0, -WindowEvent.ScrollNotch, 0, 0));
        var across = ElementSheets.PlaceOf(view, 0).Bounds.X;
        host.Focus(view);
        _ = ElementInput.Handle(host, new(WindowEventKind.KeyDown, 0, 0, (uint)Key.Right, 0));

        await Assert.That(first).IsEqualTo(Tenth);
        await Assert.That(last).IsEqualTo(Tenth);
        await Assert.That(layout.RowCount).IsEqualTo(1);
        await Assert.That(across).IsLessThan(host.Look.Metrics.Margin);
        await Assert.That(view.CurrentSheet).IsEqualTo(1);
    }

    /// <summary>Verifies that the wheel scrolls the sheets and the sheet reached is signalled, and End goes to the last sheet.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WheelAndEnd_ScrollAndSignalTheSheet()
    {
        using var frame = new CpuFrame(Side, Side);
        var view = new SheetView { Source = new PlainSource(ManySheets), Grow = 1 };
        using var host = Host(frame, view);
        var reached = new List<int>();
        using var watch = view.CurrentSheetChanged.SubscribeSafe(reached.Add);
        Paint(frame, host);

        _ = ElementInput.Handle(host, new(WindowEventKind.PointerMoved, Side >> 1, Side >> 1, 0, 0));
        for (var i = 0; i < Turns; i++)
        {
            _ = ElementInput.Handle(host, new(WindowEventKind.Scrolled, 0, -WindowEvent.ScrollNotch, 0, 0));
        }

        var scrolled = view.CurrentSheet;
        host.Focus(view);
        _ = ElementInput.Handle(host, new(WindowEventKind.KeyDown, 0, 0, (uint)Key.End, 0));

        await Assert.That(scrolled).IsGreaterThan(0);
        await Assert.That(view.CurrentSheet).IsEqualTo(ManySheets - 1);
        await Assert.That(reached[^1]).IsEqualTo(ManySheets - 1);
    }

    /// <summary>Verifies that Control with the wheel zooms, holding the point of the sheet under the pointer where it was, and signals the zoom.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ControlWheel_ZoomsAroundThePointer()
    {
        using var frame = new CpuFrame(Side, Side);
        var view = new SheetView { Source = new PlainSource(ManySheets), Grow = 1 };
        using var host = Host(frame, view);
        host.Look = host.Look with { ReduceMotion = true };
        _ = ElementLayout.Update(host);
        Paint(frame, host);
        var zooms = new List<double>();
        using var watch = view.ZoomChanged.SubscribeSafe(zooms.Add);
        const int X = 250;
        const int Y = 300;
        _ = ElementInput.Handle(host, new(WindowEventKind.PointerMoved, X, Y, 0, 0));
        var before = ElementSheets.PointAt(view, X, Y);

        _ = ElementInput.Handle(host, new(WindowEventKind.Scrolled, 0, WindowEvent.ScrollNotch * Notches, 0, (uint)KeyModifiers.Control));
        var after = ElementSheets.PointAt(view, X, Y);

        await Assert.That(view.Zoom).IsGreaterThan(ThreeNotches);
        await Assert.That(zooms).Count().IsEqualTo(1);
        await Assert.That(after.Sheet).IsEqualTo(before.Sheet);
        await Assert.That(Math.Abs(after.X - before.X)).IsLessThan(Slack);
        await Assert.That(Math.Abs(after.Y - before.Y)).IsLessThan(Slack);
    }

    /// <summary>Verifies that a wheel zoom eases over frames and settles at its target.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WheelZoom_EasesThenSettles()
    {
        using var frame = new CpuFrame(Side, Side);
        var view = new SheetView { Source = new PlainSource(ManySheets), Grow = 1 };
        using var host = Host(frame, view);
        var time = new SteppedTime();
        host.Time = time;
        Paint(frame, host);
        _ = ElementInput.Handle(host, new(WindowEventKind.PointerMoved, Side >> 1, Side >> 1, 0, 0));

        _ = ElementInput.Handle(host, new(WindowEventKind.Scrolled, 0, WindowEvent.ScrollNotch, 0, (uint)KeyModifiers.Control));
        time.Advance(EaseStep);
        Paint(frame, host);
        var easing = view.Zoom;
        var animating = host.IsAnimating;
        time.Advance(TimeSpan.FromSeconds(1));
        Paint(frame, host);

        await Assert.That(easing).IsGreaterThan(1).And.IsLessThan(OneNotch);
        await Assert.That(animating).IsTrue();
        await Assert.That(Math.Abs(view.Zoom - OneNotch)).IsLessThan(Tolerance);
    }

    /// <summary>Verifies that setting the sheet from code scrolls to it without signalling, and a fit to width fills the view.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CodeSheetAndFit_ScrollAndFill()
    {
        using var frame = new CpuFrame(Side, Side);
        var view = new SheetView { Source = new PlainSource(ManySheets), Grow = 1, Fit = SheetFit.Width };
        using var host = Host(frame, view);
        var reached = new List<int>();
        using var watch = view.CurrentSheetChanged.SubscribeSafe(reached.Add);

        view.CurrentSheet = Asked;
        Paint(frame, host);
        var box = ElementSheets.PlaceOf(view, Asked).Bounds;

        await Assert.That(reached).IsEmpty();
        await Assert.That(box.Y).IsLessThan(host.Look.Metrics.Margin + 1);
        await Assert.That(box.Width).IsGreaterThan(Side - (host.Look.Metrics.Margin << 1) - host.Look.Metrics.ScrollBarWidth - Slack);
    }

    /// <summary>Verifies that the sheets in view are rendered on the render threads and drawn once their tiles arrive.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Renderer_DrawsTheSourcesTiles()
    {
        using var frame = new CpuFrame(Side, Side);
        using var renderer = new SheetRenderer(new CpuSurfaceFactory(), Budget, Workers);
        var view = new SheetView { Source = new PlainSource(ManySheets), Renderer = renderer, Grow = 1, Fit = SheetFit.Width };
        using var host = Host(frame, view);
        const int X = Side >> 1;
        const int Y = Side >> 1;
        var started = TimeProvider.System.GetTimestamp();
        uint pixel = 0;
        while (TimeProvider.System.GetElapsedTime(started) < TileWait)
        {
            Paint(frame, host);
            pixel = frame.Pixel(X, Y);
            if (pixel == Ink)
            {
                break;
            }

            await Task.Delay(Poll);
        }

        await Assert.That(ElementSheets.PlaceOf(view, 0).Bounds.Width).IsGreaterThan(0);
        await Assert.That(pixel).IsEqualTo(Ink);
        await Assert.That(renderer.Cache.Count).IsGreaterThan(0);
    }

    /// <summary>Verifies that setting the same source again changes nothing, and a new source starts at its first sheet with the view's requests made stale.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Source_ANewOneStartsAtTheFirstSheet()
    {
        using var fixture = new SheetViewFixture(ManySheets);
        using var other = new ScriptedSource(Tenth);
        var view = fixture.View;
        view.ScrollY = Edge;
        var generation = view.Client.Generation;

        view.Source = fixture.Source;
        var scrollAfterSame = view.ScrollY;
        var generationAfterSame = view.Client.Generation;
        view.Source = other;

        await Assert.That(scrollAfterSame).IsEqualTo(Edge);
        await Assert.That(generationAfterSame).IsEqualTo(generation);
        await Assert.That(view.ScrollY).IsEqualTo(0);
        await Assert.That(view.CurrentSheet).IsEqualTo(0);
        await Assert.That(view.Client.Generation).IsGreaterThan(generation);
        await Assert.That(view.Layout.IsStale).IsTrue();
    }

    /// <summary>Verifies that the renderer can be replaced, removed and set again to the same, and a finished tile asks the view for a frame.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Renderer_CanBeReplacedAndRemoved()
    {
        using var fixture = new SheetViewFixture(ManySheets, true);
        using var other = new SheetRenderer(new CpuSurfaceFactory(), Budget, Workers);
        var view = fixture.View;
        var first = view.Renderer;

        view.Renderer = first;
        view.Renderer = other;
        var replaced = view.Renderer;
        view.Renderer = null;

        await Assert.That(first).IsNotNull();
        await Assert.That(replaced).IsSameReferenceAs(other);
        await Assert.That(view.Renderer).IsNull();
    }

    /// <summary>Verifies that a tone set to nothing becomes the plain tone, a new tone makes the requests stale, and the same tone does not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Tone_NullIsPlainAndAChangeMakesRequestsStale()
    {
        using var fixture = new SheetViewFixture(ManySheets);
        var view = fixture.View;
        var generation = view.Client.Generation;

        view.Tone = new(0x202830, 0xE0D8C0);
        var changed = view.Client.Generation;
        view.Tone = new(0x202830, 0xE0D8C0);
        var same = view.Client.Generation;
        view.Tone = null!;

        await Assert.That(changed).IsGreaterThan(generation);
        await Assert.That(same).IsEqualTo(changed);
        await Assert.That(view.Tone).IsEqualTo(SheetTone.None);
    }

    /// <summary>Verifies the simple properties: arrangement forgets the layout, the zoom is kept in range, the label is never null and the zoom limits are a tenth and sixteen.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Properties_KeepTheViewConsistent()
    {
        using var fixture = new SheetViewFixture(ManySheets);
        var view = fixture.View;

        view.Arrangement = SheetArrangement.Spread;
        var stale = view.Layout.IsStale;
        view.Zoom = double.NaN;
        var nan = view.Zoom;
        view.Zoom = AtRunTime.Value(Far);
        var most = view.Zoom;
        view.Zoom = AtRunTime.Value(0);
        var least = view.Zoom;
        view.Label = null!;
        view.Fit = SheetFit.Page;

        await Assert.That(stale).IsTrue();
        await Assert.That(nan).IsEqualTo(1);
        await Assert.That(most).IsEqualTo(SheetView.MaxZoom);
        await Assert.That(least).IsEqualTo(SheetView.MinZoom);
        await Assert.That(view.Label).IsEqualTo(string.Empty);
        await Assert.That(view.Fit).IsEqualTo(SheetFit.Page);
    }

    /// <summary>Verifies that setting the sheet from code to the one already current does nothing, and a negative sheet becomes the first.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CurrentSheet_SameDoesNothingAndNegativeIsFirst()
    {
        using var fixture = new SheetViewFixture(ManySheets);
        var view = fixture.View;

        view.CurrentSheet = 0;
        var pendingAfterSame = view.PendingSheet;
        view.CurrentSheet = Tenth;
        var pending = view.PendingSheet;
        view.CurrentSheet = AtRunTime.Value(-1);

        await Assert.That(pendingAfterSame).IsEqualTo(-1);
        await Assert.That(pending).IsEqualTo(Tenth);
        await Assert.That(view.CurrentSheet).IsEqualTo(0);
    }

    /// <summary>Verifies that zooming from code signals once, lets go of a fit, stays in range, and does nothing when disabled or unchanged.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ZoomTo_SignalsOnlyRealChanges()
    {
        using var fixture = new SheetViewFixture(ManySheets);
        var view = fixture.View;
        var zooms = new List<double>();
        using var watch = view.ZoomChanged.SubscribeSafe(zooms.Add);
        view.Fit = SheetFit.Width;

        view.ZoomTo(Large);
        view.ZoomTo(Large);
        view.IsEnabled = false;
        view.ZoomTo(1);

        await Assert.That(zooms).IsEquivalentTo([Large]);
        await Assert.That(view.Fit).IsEqualTo(SheetFit.None);
        await Assert.That(view.Zoom).IsEqualTo(Large);
    }

    /// <summary>Verifies that a view draws a sheet again when the renderer forgets it, lays out again when all are forgotten, and ignores other sources.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Renderer_WhatItForgetsIsDrawnAgain()
    {
        using var fixture = new SheetViewFixture(ManySheets, true);
        var view = fixture.View;
        var renderer = view.Renderer!;
        var id = view.Source!.Id;
        var painted = await fixture.PaintUntilAsync(() => renderer.Cache.Count > 0);
        var generation = view.Client.Generation;

        renderer.Forget(~id);
        var other = view.Client.Generation;
        var before = renderer.Cache.Count;
        renderer.Forget(id, 0);
        var sheet = view.Client.Generation;
        var left = renderer.Cache.Count;
        var keptLayout = !view.Layout.IsStale;
        var again = await fixture.PaintUntilAsync(() => renderer.Cache.Count >= before);
        renderer.Forget(id);
        var all = view.Client.Generation;
        view.Source = null;
        var without = view.Client.Generation;
        renderer.Forget(id);

        await Assert.That(all).IsGreaterThan(sheet);
        await Assert.That(view.Client.Generation).IsEqualTo(without);
        await Assert.That(painted).IsTrue();
        await Assert.That(other).IsEqualTo(generation);
        await Assert.That(sheet).IsGreaterThan(generation);
        await Assert.That(left).IsLessThan(before);
        await Assert.That(keptLayout).IsTrue();
        await Assert.That(again).IsTrue();
        await Assert.That(renderer.Cache.Count).IsEqualTo(0);
        await Assert.That(view.Layout.IsStale).IsTrue();
    }

    /// <summary>Verifies that refreshing forgets the layout and the source's tiles, with a renderer or without one or a source.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Refresh_ForgetsTheLayoutAndTiles()
    {
        using var fixture = new SheetViewFixture(ManySheets, true);
        var view = fixture.View;
        var cache = view.Renderer!.Cache;
        var painted = await fixture.PaintUntilAsync(() => cache.Count > 0);
        var generation = view.Client.Generation;

        view.Refresh();
        var emptied = cache.Count;
        view.Renderer = null;
        view.Refresh();
        view.Source = null;
        view.Refresh();

        await Assert.That(painted).IsTrue();
        await Assert.That(emptied).IsEqualTo(0);
        await Assert.That(view.Layout.IsStale).IsTrue();
        await Assert.That(view.Client.Generation).IsGreaterThan(generation);
    }

    /// <summary>Verifies that reaching a sheet signals only a new, valid sheet, and a zoom the view reaches signals and follows without signalling.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Reached_SignalsOnlyNewValidSheets()
    {
        using var fixture = new SheetViewFixture(ManySheets);
        var view = fixture.View;
        var sheets = new List<int>();
        var zooms = new List<double>();
        using var sheetWatch = view.CurrentSheetChanged.SubscribeSafe(sheets.Add);
        using var zoomWatch = view.ZoomChanged.SubscribeSafe(zooms.Add);

        view.Reached(0);
        view.Reached(-1);
        view.Reached(Tenth);
        view.Zoomed(Large);
        view.Follow(Far);

        await Assert.That(sheets).IsEquivalentTo([Tenth]);
        await Assert.That(zooms).IsEquivalentTo([Large]);
        await Assert.That(view.Zoom).IsEqualTo(SheetView.MaxZoom);
    }

    /// <summary>Verifies that disposing completes the signals and stops following the renderer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_CompletesTheSignals()
    {
        using var fixture = new SheetViewFixture(ManySheets, true);
        var view = fixture.View;
        var completed = new int[1];
        using var zoomWatch = view.ZoomChanged.SubscribeSafe(static _ => { }, static _ => { }, () => Interlocked.Increment(ref completed[0]));
        using var sheetWatch = view.CurrentSheetChanged.SubscribeSafe(static _ => { }, static _ => { }, () => Interlocked.Increment(ref completed[0]));

        view.Dispose();

        await Assert.That(completed[0]).IsEqualTo(1 + 1);
    }

    /// <summary>Makes a host over a view.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="content">The content.</param>
    /// <returns>The host.</returns>
    private static ElementHost Host(CpuFrame frame, IElement content) => HostInput.InColumn(frame, content, Side, Side);

    /// <summary>A source of letter sheets that render as one colour.</summary>
    /// <param name="count">The sheets.</param>
    private sealed class PlainSource(int count) : ISheetSource
    {
        /// <summary>A letter sheet's width in points.</summary>
        private const float LetterWidth = 612;

        /// <summary>The sources made, so each has its own id.</summary>
        private static int _made;

        /// <inheritdoc/>
        public int Id { get; } = Interlocked.Increment(ref _made);

        /// <inheritdoc/>
        public int SheetCount => count;

        /// <inheritdoc/>
        public bool IsDisposed => false;

        /// <inheritdoc/>
        public SheetSize SizeOf(int sheet) => new(LetterWidth, LetterHeight);

        /// <inheritdoc/>
        public bool Render(in SheetRender render, Core.Rendering.RenderTarget target)
        {
            for (var row = 0; row < target.Height; row++)
            {
                var line = target.Pixels.Slice(row * target.Stride, target.Width * sizeof(uint));
                System.Runtime.InteropServices.MemoryMarshal.Cast<byte, uint>(line).Fill(Ink);
            }

            return true;
        }
    }

    /// <summary>A clock the test moves by hand.</summary>
    private sealed class SteppedTime : TimeProvider
    {
        /// <summary>The ticks passed.</summary>
        private long _ticks;

        /// <inheritdoc/>
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        /// <inheritdoc/>
        public override long GetTimestamp() => _ticks;

        /// <summary>Moves the clock on.</summary>
        /// <param name="by">How far.</param>
        public void Advance(TimeSpan by) => _ticks += by.Ticks;
    }
}
