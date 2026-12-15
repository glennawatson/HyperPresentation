// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks a range slider keeps its ends in order and moves the right handle by pointer and keyboard.</summary>
public sealed class RangeSliderTests
{
    /// <summary>The frame's width.</summary>
    private const int Width = 640;

    /// <summary>The frame's height.</summary>
    private const int Height = 240;

    /// <summary>A lower end.</summary>
    private const double Low = 20;

    /// <summary>An upper end.</summary>
    private const double High = 80;

    /// <summary>The most value.</summary>
    private const double Most = 100;

    /// <summary>The step a page key moves by with the usual step of 1.</summary>
    private const double Page = 10;

    /// <summary>The most changes a sample makes.</summary>
    private const int MostChanges = 20;

    /// <summary>A share of the range.</summary>
    private const double Quarter = 0.25;

    /// <summary>Checks ends set from code stay in order and in range, and a changed range pulls them in.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Ends_StayInOrderAndInRange()
    {
        using var range = new RangeSlider { Lower = Low, Upper = High };
        var lower = range.Lower;
        range.Lower = High + Page;
        var pushed = range.Lower;
        range.Upper = Low - Page;
        var held = range.Upper;
        range.Upper = double.NaN;
        var notANumber = range.Upper;
        range.Maximum = Low;
        var shrunk = range.Upper;
        range.Minimum = Low;
        range.Maximum = Low;

        await Assert.That(lower).IsEqualTo(Low);
        await Assert.That(pushed).IsEqualTo(High);
        await Assert.That(held).IsEqualTo(High);
        await Assert.That(notANumber).IsEqualTo(High);
        await Assert.That(shrunk).IsEqualTo(Low);
        await Assert.That(range.LowerFraction).IsEqualTo(0);
        await Assert.That(range.UpperFraction).IsEqualTo(0);
        await Assert.That(range.Steps).IsEqualTo(0);
        await Assert.That(new RangeSlider { Step = 0 }.PageStep).IsEqualTo(Page);
        await Assert.That(new RangeSlider().PageStep).IsEqualTo(Page);
    }

    /// <summary>Checks a change moves only the active handle, snapped, never past the other, and signals once per change.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Change_MovesTheActiveHandle()
    {
        using var range = new RangeSlider { Lower = Low, Upper = High, Step = Page };
        var lowers = new List<double>();
        var uppers = new List<double>();
        using var lowerWatch = range.LowerChanged.SubscribeSafe(lowers.Add);
        using var upperWatch = range.UpperChanged.SubscribeSafe(uppers.Add);

        range.Change(Low + 1 + 1 + 1 + 1 + 1 + 1);
        range.Change(Most);
        range.Change(Most);
        range.IsUpperActive = true;
        range.Change(0);
        range.Step = 0;
        range.Change(Most - 1);
        range.IsEnabled = false;
        range.Change(Most);

        await Assert.That(lowers).IsEquivalentTo(new[] { Low + Page, High });
        await Assert.That(uppers).IsEquivalentTo(new[] { Most - 1 });
        await Assert.That(range.ActiveValue).IsEqualTo(Most - 1);
    }

    /// <summary>Checks any changes in any order keep the least, lower, upper and most values in order.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyChanges_KeepTheEndsInOrder()
    {
        var change = Gen.Select(Gen.Bool, Gen.Double[-Most, Most + Most], static (upper, value) => new RangeChange(upper, value));
        Gen.Select(Gen.Double[-Most, Most], Gen.Double[-Most, Most], change.Array[0, MostChanges]).Sample(static (least, most, changes) =>
        {
            using var range = new RangeSlider { Minimum = least, Maximum = most };
            foreach (var step in changes)
            {
                range.IsUpperActive = step.Upper;
                range.Change(step.Value);
            }

            return range.Minimum <= range.Lower && range.Lower <= range.Upper && range.Upper <= Math.Max(range.Minimum, range.Maximum);
        });
    }

    /// <summary>Checks a press takes the nearer handle and a drag moves it, and where both sit together the side pressed decides.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pointer_TakesTheNearerHandle()
    {
        using var range = new RangeSlider { Lower = Low, Upper = High };
        using var driver = Driver(range);
        var y = range.Bounds.Y + (range.Bounds.Height / (1 + 1));

        _ = driver.Down(XAt(driver, range, Quarter), y);
        _ = driver.Move(XAt(driver, range, Quarter + (Quarter / (1 + 1 + 1 + 1 + 1))), y);
        driver.Paint();
        _ = driver.Up(XAt(driver, range, Quarter + (Quarter / (1 + 1 + 1 + 1 + 1))), y);
        var lower = range.Lower;
        _ = driver.Down(XAt(driver, range, 1), y);
        _ = driver.Up(XAt(driver, range, 1), y);
        var upper = range.Upper;

        range.Upper = High;
        range.Lower = High;
        var content = new RangeSliderContent(range.LowerFraction, range.UpperFraction, false, -1, 0);
        var below = RangeSliderPainter.NearestHandle(driver.Host.Look, range.Bounds, content, XAt(driver, range, Quarter));
        var above = RangeSliderPainter.NearestHandle(driver.Host.Look, range.Bounds, content, XAt(driver, range, 1));
        range.IsEnabled = false;
        ElementRangeSliders.Press(driver.Host.Look, range, XAt(driver, range, 0));

        await Assert.That(lower).IsEqualTo(Low + Page);
        await Assert.That(upper).IsEqualTo(Most);
        await Assert.That(below).IsEqualTo(0);
        await Assert.That(above).IsEqualTo(1);
        await Assert.That(range.Lower).IsEqualTo(High);
    }

    /// <summary>Checks the handle under the pointer lights, where both sit together the active one, and leaving puts it out.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Hover_LightsTheHandleUnderThePointer()
    {
        using var range = new RangeSlider { Lower = Low, Upper = High };
        using var driver = Driver(range);
        var y = range.Bounds.Y + (range.Bounds.Height / (1 + 1));

        _ = driver.Move(XAt(driver, range, range.UpperFraction), y);
        var upper = range.HoverHandle;
        var same = ElementRangeSliders.Hover(driver.Host.Look, range, XAt(driver, range, range.UpperFraction));
        _ = driver.Move(XAt(driver, range, range.LowerFraction), y);
        var lower = range.HoverHandle;
        driver.Paint();
        _ = driver.Move(XAt(driver, range, (range.LowerFraction + range.UpperFraction) / (1 + 1)), y);
        var neither = range.HoverHandle;
        range.Upper = Low;
        range.IsUpperActive = true;
        _ = driver.Move(XAt(driver, range, range.LowerFraction), y);
        var together = range.HoverHandle;
        _ = driver.Leave();

        await Assert.That(upper).IsEqualTo(1);
        await Assert.That(same).IsFalse();
        await Assert.That(lower).IsEqualTo(0);
        await Assert.That(neither).IsEqualTo(-1);
        await Assert.That(together).IsEqualTo(1);
        await Assert.That(range.HoverHandle).IsEqualTo(-1);
        await Assert.That(ElementRangeSliders.Hover(driver.Host.Look, new Label(), 0)).IsFalse();
    }

    /// <summary>Checks the keys move the active handle as a slider's keys move its handle.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Keys_MoveTheActiveHandle()
    {
        using var range = new RangeSlider { Lower = Low, Upper = High };
        using var driver = Driver(range);
        driver.Host.Focus(range);

        _ = driver.Key(Key.Right);
        _ = driver.Key(Key.Up);
        _ = driver.Key(Key.Left);
        _ = driver.Key(Key.PageUp);
        var stepped = range.Lower;
        _ = driver.Key(Key.PageDown);
        _ = driver.Key(Key.Down);
        _ = driver.Key(Key.End);
        var end = range.Lower;
        _ = driver.Key(Key.Home);
        var used = driver.Key(Key.A);
        range.Step = 0;
        _ = driver.Key(Key.Right);

        await Assert.That(stepped).IsEqualTo(Low + 1 + Page);
        await Assert.That(end).IsEqualTo(High);
        await Assert.That(used).IsFalse();
        await Assert.That(range.Lower).IsEqualTo(Page);
        await Assert.That(ElementRangeSliders.Key(new Label(), Key.Right)).IsFalse();
    }

    /// <summary>Checks Tab goes from the lower handle to the upper before it leaves, Shift+Tab comes back in on the upper, and Control+Tab is left alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Tab_VisitsBothHandles()
    {
        using var before = new Button { Text = "Before" };
        using var after = new Button { Text = "After" };
        using var range = new RangeSlider { Lower = Low, Upper = High };
        using var column = new Column();
        column.Add(before);
        column.Add(range);
        column.Add(after);
        using var driver = new ElementDriver(column, Width, Height);
        driver.Host.Focus(before);

        _ = driver.Key(Key.Tab);
        var enteredLower = driver.Host.Focused == range && !range.IsUpperActive;
        _ = driver.Key(Key.Tab);
        var movedUpper = driver.Host.Focused == range && range.IsUpperActive;
        driver.Paint();
        _ = driver.Key(Key.Tab);
        var left = driver.Host.Focused;
        _ = driver.Key(Key.Tab, KeyModifiers.Shift);
        var enteredUpper = driver.Host.Focused == range && range.IsUpperActive;
        _ = driver.Key(Key.Tab, KeyModifiers.Shift);
        var backLower = driver.Host.Focused == range && !range.IsUpperActive;
        var control = ElementRangeSliders.Tab(driver.Host, Key.Tab, KeyModifiers.Control);
        var other = ElementRangeSliders.Tab(driver.Host, Key.A, KeyModifiers.None);
        range.IsEnabled = false;
        var disabled = ElementRangeSliders.Tab(driver.Host, Key.Tab, KeyModifiers.None);
        driver.Host.Focus(before);
        var elsewhere = ElementRangeSliders.Tab(driver.Host, Key.Tab, KeyModifiers.None);

        await Assert.That(enteredLower).IsTrue();
        await Assert.That(movedUpper).IsTrue();
        await Assert.That(left).IsEqualTo(after);
        await Assert.That(enteredUpper).IsTrue();
        await Assert.That(backLower).IsTrue();
        await Assert.That(control).IsFalse();
        await Assert.That(other).IsFalse();
        await Assert.That(disabled).IsFalse();
        await Assert.That(elsewhere).IsFalse();
    }

    /// <summary>Checks a reader hears a horizontal slider whose value is the active handle's.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Reader_FollowsTheActiveHandle()
    {
        using var range = new RangeSlider { Lower = Low, Upper = High };
        var lower = ElementKinds.ValueOf(range);
        range.IsUpperActive = true;

        await Assert.That(ElementKinds.Role(range)).IsEqualTo(AccessibleRole.Slider);
        await Assert.That(lower).IsEqualTo(Low);
        await Assert.That(ElementKinds.ValueOf(range)).IsEqualTo(High);
        await Assert.That(ElementKinds.States(range)).IsEqualTo(AccessibleStates.Horizontal);
        await Assert.That(ElementInput.IsFocusable(range)).IsTrue();
    }

    /// <summary>Draws range sliders, with ticks, focused and disabled, into the gallery for review.</summary>
    /// <param name="cancellationToken">The test's cancellation.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Gallery_DrawsRanges(CancellationToken cancellationToken)
    {
        using var frame = new CpuFrame(Width, Height);
        using var column = new Column();
        var plain = new RangeSlider { Lower = Low, Upper = High };
        var ticks = new RangeSlider { Maximum = Page, Lower = 1 + 1, Upper = Page - 1 - 1, ShowTicks = true, IsUpperActive = true };
        var disabled = new RangeSlider { Lower = Low, Upper = High, IsEnabled = false };
        column.Add(plain);
        column.Add(ticks);
        column.Add(disabled);
        using var host = await ElementsGallery.DrawAsync(frame, Theming.SoftPalettes.Light, "elements-ranges.png", column, cancellationToken);

        await Assert.That(plain.Bounds.Width).IsGreaterThan((double)Width / (1 + 1));
        await Assert.That(ticks.Steps).IsEqualTo((int)Page);
    }

    /// <summary>Builds a driver around one range slider in a column.</summary>
    /// <param name="range">The range slider.</param>
    /// <returns>The driver.</returns>
    private static ElementDriver Driver(RangeSlider range)
    {
        var column = new Column();
        column.Add(range);
        return new(column, Width, Height);
    }

    /// <summary>Gets the x of a handle's centre at a share of the range.</summary>
    /// <param name="driver">The driver.</param>
    /// <param name="range">The range slider.</param>
    /// <param name="fraction">The share.</param>
    /// <returns>The x.</returns>
    private static double XAt(ElementDriver driver, RangeSlider range, double fraction)
    {
        var handle = SliderPainter.HandleBounds(driver.Host.Look, range.Bounds, fraction);
        return handle.X + (handle.Width / (1 + 1));
    }

    /// <summary>One change a sample makes.</summary>
    /// <param name="Upper">Whether it moves the upper handle.</param>
    /// <param name="Value">The value it moves the handle to.</param>
    private sealed record RangeChange(bool Upper, double Value);
}
