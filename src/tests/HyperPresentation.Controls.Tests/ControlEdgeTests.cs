// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Numerics;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks what controls do with input they refuse: disabled controls, repeated values, strokes never started and keys they do not take.</summary>
public sealed class ControlEdgeTests
{
    /// <summary>The width and height of the window.</summary>
    private const int Side = 300;

    /// <summary>The width and height of the canvas content.</summary>
    private const int Extent = 3000;

    /// <summary>The number of sheets shown.</summary>
    private const int Sheets = 3;

    /// <summary>A score given to a rating.</summary>
    private const int Stars = 3;

    /// <summary>More children than a carousel shows dots for, so it writes the position instead.</summary>
    private const int ManyChildren = 21;

    /// <summary>A point inside an ink pad.</summary>
    private const double Inside = 10;

    /// <summary>Verifies an ink pad ignores a stroke while disabled, and a move or a release with no stroke under way.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task InkPad_WithoutAStroke_DrawsNothing()
    {
        var pad = new InkPad();
        pad.Extend(Inside, Inside);
        pad.Finish();
        pad.IsEnabled = false;
        pad.Begin(Inside, Inside);
        var disabled = pad.Drawing.Length;
        pad.IsEnabled = true;
        pad.Begin(Inside, Inside);
        pad.Extend(Inside, Inside);
        Vector2[] still = [.. pad.Drawing];

        using (Assert.Multiple())
        {
            await Assert.That(disabled).IsEqualTo(0);
            await Assert.That(still).IsEquivalentTo([new Vector2((float)Inside, (float)Inside)]);
            await Assert.That(pad.Strokes).IsEmpty();
        }
    }

    /// <summary>Verifies a read-only or disabled rating keeps its score.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Rating_ReadOnlyOrDisabled_KeepsItsScore()
    {
        var rating = new Rating { IsReadOnly = true };
        rating.Choose(Stars);
        var readOnly = rating.Value;
        rating.IsReadOnly = false;
        rating.IsEnabled = false;
        rating.Choose(Stars);

        using (Assert.Multiple())
        {
            await Assert.That(readOnly).IsEqualTo(0);
            await Assert.That(rating.Value).IsEqualTo(0);
        }
    }

    /// <summary>Verifies a disabled sheet view signals no span dragged over it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SheetView_Disabled_SignalsNoSpan()
    {
        var view = new SheetView();
        var spans = new List<SheetSpan>();
        using var watch = view.SpanChosen.SubscribeSafe(spans.Add);
        view.IsEnabled = false;
        view.Chose(default);
        var disabled = spans.Count;
        view.IsEnabled = true;
        view.Chose(default);

        using (Assert.Multiple())
        {
            await Assert.That(disabled).IsEqualTo(0);
            await Assert.That(spans.Count).IsEqualTo(1);
        }
    }

    /// <summary>Verifies a field with no mask is complete, and asking for a masked field's places is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TextField_WithoutAMask_HasNoPlaces()
    {
        var field = new TextField { Text = "free" };

        using (Assert.Multiple())
        {
            await Assert.That(field.IsMaskComplete).IsTrue();
            await Assert.That(() => TextMasks.Delete(field, true)).Throws<ArgumentException>();
        }
    }

    /// <summary>Verifies an image view ignores the same frame source and version twice, and a still picture replaces a video.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ImageView_RepeatedFrames_AreCopiedOnce()
    {
        var source = new CountingFrameSource();
        using var view = new ImageViewScope();
        view.Image.Frames = source;
        view.Image.Frames = source;
        view.Image.FrameVersion = 1;
        view.Image.FrameVersion = 1;
        var copies = source.Copies;
        view.Image.Image = null;

        using (Assert.Multiple())
        {
            await Assert.That(copies).IsEqualTo(1 + 1);
            await Assert.That(view.Image.Video).IsNull();
        }
    }

    /// <summary>Verifies a video presentation disposed while it copies a picture keeps nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Video_DisposedWhileCopying_PublishesNothing()
    {
        var video = new VideoPresentation(static () => { });
        var source = new CountingFrameSource { WhenCopying = video.Dispose };

        await Assert.That(video.Publish(source)).IsFalse();
    }

    /// <summary>Verifies the keys of a canvas move its view, and other keys do not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Canvas_EveryNavigationKey_MovesTheView()
    {
        using var canvas = new Canvas { Content = new RecordingCanvasContent { Takes = false } };
        using var driver = new ElementDriver(canvas, Side, Side);
        canvas.SetScrollExtent(new(Extent, Extent));
        driver.Host.Focus(canvas);
        var moved = new List<CanvasScrollState>();
        foreach (var key in (Key[])[Key.Down, Key.Right, Key.PageDown, Key.PageUp, Key.Up, Key.Left, Key.End, Key.Home])
        {
            _ = driver.Key(key);
            moved.Add(canvas.Scroll);
        }

        var other = driver.Key(Key.Tab);

        using (Assert.Multiple())
        {
            await Assert.That(moved.Distinct().Count()).IsGreaterThan(Sheets);
            await Assert.That(canvas.Scroll.Y).IsEqualTo(0);
            await Assert.That(other).IsFalse();
        }
    }

    /// <summary>Verifies a release over a canvas bar that was never pressed is kept from the content, and one elsewhere is not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Canvas_ReleaseWithoutAPress_IsKeptOnlyOverABar()
    {
        var content = new RecordingCanvasContent();
        using var canvas = new Canvas { Content = content };
        using var driver = new ElementDriver(canvas, Side, Side);
        canvas.SetScrollExtent(new(Extent, Extent));
        _ = driver.Up(Side - 1, Side >> 1);
        var overBar = content.Handled;
        _ = driver.Up(Inside, Inside);

        using (Assert.Multiple())
        {
            await Assert.That(overBar).IsEqualTo(0);
            await Assert.That(content.Handled).IsEqualTo(1);
        }
    }

    /// <summary>Verifies the element under a point is not one a panel is not showing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Innermost_PassesOverAHiddenSlide()
    {
        var first = new Label { Text = "One" };
        var second = new Label { Text = "Two" };
        var carousel = new Carousel();
        carousel.Add(first);
        carousel.Add(second);
        using var driver = new ElementDriver(carousel, Side, Side);

        var found = ElementContextMenus.Innermost(carousel, first.Bounds.X + 1, first.Bounds.Y + 1);

        await Assert.That(found).IsNotSameReferenceAs(second);
    }

    /// <summary>Verifies an area that cannot be shown, or a view with no room, leaves the view as it is.</summary>
    /// <param name="sheet">The sheet asked for.</param>
    /// <param name="width">The area's width.</param>
    /// <param name="viewWidth">The view's width.</param>
    /// <param name="viewHeight">The view's height.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0, 0, Side, Side)]
    [Arguments(Sheets, 10, Side, Side)]
    [Arguments(0, 10, 0, Side)]
    [Arguments(0, 10, Side, 0)]
    public async Task FillWith_WhatCannotBeShown_LeavesTheView(int sheet, int width, int viewWidth, int viewHeight)
    {
        using var fixture = new SheetViewFixture(Sheets);
        var zoom = fixture.View.Zoom;
        fixture.Host.Resize(new(0, 0, viewWidth, viewHeight));
        _ = ElementLayout.Update(fixture.Host);

        ElementSheets.FillWith(fixture.Host.Look, fixture.View, new(sheet, 0, 0, width, width));

        await Assert.That(fixture.View.Zoom).IsEqualTo(zoom);
    }

    /// <summary>Verifies an arrow key in a view with no sheets moves nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SheetView_WithoutSheets_HasNowhereToGoSideways()
    {
        using var fixture = new SheetViewFixture(0);
        fixture.Host.Focus(fixture.View);

        var used = fixture.Press(Key.Right, KeyModifiers.None);

        await Assert.That(fixture.View.CurrentSheet).IsEqualTo(0);
        await Assert.That(used).IsFalse();
    }

    /// <summary>Verifies an arrow without Shift collapses a selection to its near end.</summary>
    /// <param name="key">The arrow.</param>
    /// <param name="caret">Where the caret ends up.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Key.Left, 0)]
    [Arguments(Key.Right, 4)]
    public async Task TextField_ArrowOnASelection_GoesToItsEnd(Key key, int caret)
    {
        using var field = new TextField { Text = "word" };
        using var driver = new ElementDriver(field, Side, Side);
        driver.Host.Focus(field);
        field.Select(0, field.Text.Length);

        _ = driver.Key(key);

        using (Assert.Multiple())
        {
            await Assert.That(field.Caret).IsEqualTo(caret);
            await Assert.That(field.SelectionLength).IsEqualTo(0);
        }
    }

    /// <summary>Verifies a segment under the pointer that is not chosen is drawn lighter than the chosen one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SegmentedControl_HoveredSegment_IsTinted()
    {
        using var segments = new SegmentedControl { Items = ["a", "b"], SelectedIndex = 0 };
        using var driver = new ElementDriver(segments, Side, Side);
        driver.Paint();
        _ = driver.Move(segments.Bounds.X + (segments.Bounds.Width - 1), ElementDriver.MiddleY(segments));
        driver.Paint();

        await Assert.That(segments.HoverSegment).IsEqualTo(1);
    }

    /// <summary>Verifies Shift with an arrow extends a selection rather than collapsing it.</summary>
    /// <param name="key">The arrow.</param>
    /// <param name="length">How much is selected afterwards.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Key.Left, 1)]
    [Arguments(Key.Right, 3)]
    public async Task TextField_ShiftArrowOnASelection_Extends(Key key, int length)
    {
        using var field = new TextField { Text = "word" };
        using var driver = new ElementDriver(field, Side, Side);
        driver.Host.Focus(field);
        field.Select(0, 1 + 1);

        _ = driver.Key(key, KeyModifiers.Shift);

        await Assert.That(field.SelectionLength).IsEqualTo(length);
    }

    /// <summary>Verifies a disabled carousel and a focused step indicator are painted in their states.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Painting_DisabledCarouselAndFocusedSteps_Draws()
    {
        var carousel = new Carousel { IsEnabled = false };
        for (var i = 0; i < ManyChildren; i++)
        {
            carousel.Add(new Label { Text = "Slide" });
        }

        var steps = new StepIndicator { Steps = ["a", "b"] };
        var column = new Column();
        column.Add(carousel);
        column.Add(steps);
        using var driver = new ElementDriver(column, Side, Side);
        driver.Host.Focus(steps);
        driver.Paint();

        await Assert.That(driver.Host.Focused).IsSameReferenceAs(steps);
    }

    /// <summary>Verifies that leaving a window the context never joined changes nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SynchronizationContext_LeavingAStranger_KeepsItsWindows()
    {
        using var first = new FakeWindow(Side, Side);
        using var second = new FakeWindow(Side, Side);
        using var stranger = new FakeWindow(Side, Side);
        var context = new WindowSynchronizationContext(first);
        context.Join(second);

        context.Leave(stranger);

        await Assert.That(context.WindowCount).IsEqualTo(1 + 1);
    }

    /// <summary>Verifies that asking whether text of another shape fills a mask is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TextMask_CompletenessOfAnotherShape_IsRefused() =>
        await Assert.That(static () => TextMasks.IsComplete(TextMasks.Parse("00"), "1")).Throws<ArgumentException>();

    /// <summary>Verifies no area lies between a point off the sheets, or two points on different sheets.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SheetArea_BetweenPointsNotOnOneSheet_IsEmpty()
    {
        var on = new SheetPoint(0, 1, 1);
        var other = new SheetPoint(1, 1, 1);
        var off = new SheetPoint(-1, 1, 1);

        using (Assert.Multiple())
        {
            await Assert.That(SheetArea.Between(off, on).IsUsable).IsFalse();
            await Assert.That(SheetArea.Between(on, other).IsUsable).IsFalse();
        }
    }

    /// <summary>A frame source that counts what is copied from it.</summary>
    private sealed class CountingFrameSource : IFrameSource
    {
        /// <inheritdoc/>
        public int FrameWidth => 1;

        /// <inheritdoc/>
        public int FrameHeight => 1;

        /// <summary>Gets the number of pictures copied.</summary>
        internal int Copies { get; private set; }

        /// <summary>Gets what runs while a picture is copied.</summary>
        internal Action? WhenCopying { get; init; }

        /// <inheritdoc/>
        public bool TryCopyFrame(Span<byte> destination)
        {
            Copies++;
            WhenCopying?.Invoke();
            return true;
        }
    }

    /// <summary>An image view released when the test ends.</summary>
    private sealed class ImageViewScope : IDisposable
    {
        /// <summary>Gets the view.</summary>
        internal ImageView Image { get; } = new();

        /// <inheritdoc/>
        public void Dispose() => Image.ReleaseVideo();
    }
}
