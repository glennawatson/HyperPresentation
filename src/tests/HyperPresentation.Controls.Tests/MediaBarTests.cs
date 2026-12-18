// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks a media bar keeps its position, plays and seeks as the user asks, shows the time, and tells readers what it is.</summary>
public sealed class MediaBarTests
{
    /// <summary>The viewport's width.</summary>
    private const int Width = 600;

    /// <summary>The viewport's height.</summary>
    private const int Height = 80;

    /// <summary>The seconds of the media most tests use: 4:56.</summary>
    private const int LengthSeconds = 296;

    /// <summary>The seconds of the position most tests start at: 1:23.</summary>
    private const int PlaceSeconds = 83;

    /// <summary>The seconds of a media that takes hours to show: 1:04:56.</summary>
    private const int LongSeconds = 3896;

    /// <summary>The seconds of a media of 12:00, whose time passes from 9:59 to 10:00 as digits.</summary>
    private const int TwelveMinutes = 720;

    /// <summary>The seconds in a minute.</summary>
    private const int MinuteSeconds = 60;

    /// <summary>The seconds in an hour.</summary>
    private const int HourSeconds = 3600;

    /// <summary>The seconds the playing clock moves in a test of the clock.</summary>
    private const int ClockTicks = 5;

    /// <summary>The number of positions a layout test tries across a media.</summary>
    private const int Samples = 40;

    /// <summary>The seconds one arrow key seeks by in most tests.</summary>
    private const int StepSeconds = 10;

    /// <summary>The index of the play button among the bar's children.</summary>
    private const int PlayChild = 0;

    /// <summary>The index of the seek bar among the bar's children.</summary>
    private const int SeekChild = 1;

    /// <summary>The index of the time among the bar's children.</summary>
    private const int TimeChild = 2;

    /// <summary>The number of children a bar makes.</summary>
    private const int ChildCount = 3;

    /// <summary>The seconds an arrow key seeks by when the step is not a useful number.</summary>
    private const int DefaultStepSeconds = 5;

    /// <summary>One half.</summary>
    private const double Half = 0.5;

    /// <summary>One quarter.</summary>
    private const double Quarter = 0.25;

    /// <summary>Three quarters.</summary>
    private const double ThreeQuarters = 0.75;

    /// <summary>One tenth.</summary>
    private const double Tenth = 0.1;

    /// <summary>One fifth.</summary>
    private const double Fifth = 0.2;

    /// <summary>Verifies the bar makes a play button, a seek bar and a time, in that order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Children_AreAButtonASeekBarAndATime()
    {
        using var bar = Bar();

        await Assert.That(bar.Children.Count).IsEqualTo(ChildCount);
        await Assert.That(bar.Children[PlayChild]).IsTypeOf<ToolButton>();
        await Assert.That(bar.Children[SeekChild]).IsTypeOf<Canvas>();
        await Assert.That(bar.Children[TimeChild]).IsTypeOf<Label>();
    }

    /// <summary>Verifies a position before 0 or after the duration is kept within them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Position_IsKeptWithinTheDuration()
    {
        using var bar = Bar();

        bar.Position = TimeSpan.FromSeconds(LengthSeconds + 1);
        var late = bar.Position;
        bar.Position = TimeSpan.FromSeconds(-1);

        await Assert.That(late).IsEqualTo(bar.Duration);
        await Assert.That(bar.Position).IsEqualTo(TimeSpan.Zero);
    }

    /// <summary>Verifies a position is kept as it is while the duration is not known, so the app can set the position first.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Position_WithUnknownDuration_IsKept()
    {
        using var bar = new MediaBar { Position = TimeSpan.FromSeconds(PlaceSeconds) };
        bar.Duration = TimeSpan.FromSeconds(LengthSeconds);

        await Assert.That(bar.Position).IsEqualTo(TimeSpan.FromSeconds(PlaceSeconds));
    }

    /// <summary>Verifies a shorter duration brings the position back, and a negative duration means not known.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Duration_ShorterThanThePosition_MovesItBack()
    {
        using var bar = Bar();

        bar.Duration = TimeSpan.FromSeconds(PlaceSeconds - 1);
        var moved = bar.Position;
        bar.Duration = TimeSpan.FromSeconds(-1);

        await Assert.That(moved).IsEqualTo(TimeSpan.FromSeconds(PlaceSeconds - 1));
        await Assert.That(bar.Duration).IsEqualTo(TimeSpan.Zero);
        await Assert.That(bar.CanSeek).IsFalse();
    }

    /// <summary>Verifies the position is a share of the duration, and 0 while the duration is not known.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Fraction_IsTheShareOfTheDuration()
    {
        using var bar = Bar();
        using var unknown = new MediaBar { Position = TimeSpan.FromSeconds(1) };

        await Assert.That(bar.Fraction).IsEqualTo((double)PlaceSeconds / LengthSeconds);
        await Assert.That(unknown.Fraction).IsEqualTo(0);
    }

    /// <summary>Verifies the app's own changes signal nothing, as only the user's do.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SettingFromCode_SignalsNothing()
    {
        using var bar = Bar();
        var signals = 0;
        using var seeks = bar.PositionChanged.SubscribeSafe(_ => signals++);
        using var toggles = bar.IsPlayingChanged.SubscribeSafe(_ => signals++);

        bar.Position = TimeSpan.FromSeconds(1);
        bar.Duration = TimeSpan.FromSeconds(LongSeconds);
        bar.IsPlaying = true;

        await Assert.That(signals).IsEqualTo(0);
    }

    /// <summary>Verifies a seek moves the position, clamped, and signals the new position once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Seek_MovesAndSignalsOnce()
    {
        using var bar = Bar();
        var seen = new List<TimeSpan>();
        using var seeks = bar.PositionChanged.SubscribeSafe(seen.Add);

        bar.Seek(TimeSpan.FromSeconds(StepSeconds));
        bar.Seek(TimeSpan.FromSeconds(StepSeconds));
        bar.Seek(TimeSpan.FromSeconds(LengthSeconds + 1));

        await Assert.That(seen).IsEquivalentTo([TimeSpan.FromSeconds(StepSeconds), TimeSpan.FromSeconds(LengthSeconds)]);
    }

    /// <summary>Verifies a seek does nothing while the duration is not known.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Seek_WithUnknownDuration_DoesNothing()
    {
        using var bar = new MediaBar();
        var signals = 0;
        using var seeks = bar.PositionChanged.SubscribeSafe(_ => signals++);

        bar.Seek(TimeSpan.FromSeconds(StepSeconds));

        await Assert.That(signals).IsEqualTo(0);
        await Assert.That(bar.Position).IsEqualTo(TimeSpan.Zero);
    }

    /// <summary>Verifies a disabled bar does not seek or play.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DisabledBar_DoesNotSeekOrPlay()
    {
        using var bar = Bar();
        bar.IsEnabled = false;

        bar.Seek(TimeSpan.Zero);
        bar.Toggle();

        await Assert.That(bar.Position).IsEqualTo(TimeSpan.FromSeconds(PlaceSeconds));
        await Assert.That(bar.IsPlaying).IsFalse();
    }

    /// <summary>Verifies a toggle turns playing over and signals whether to play.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Toggle_TurnsPlayingOverAndSignals()
    {
        using var bar = Bar();
        var seen = new List<bool>();
        using var toggles = bar.IsPlayingChanged.SubscribeSafe(seen.Add);

        bar.Toggle();
        bar.Toggle();

        await Assert.That(seen).IsEquivalentTo([true, false]);
        await Assert.That(bar.IsPlaying).IsFalse();
    }

    /// <summary>Verifies pressing the button toggles.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PlayButton_Click_Toggles()
    {
        using var bar = Bar();
        using var driver = new ElementDriver(bar, Width, Height);

        driver.Click(bar.Children[PlayChild]);

        await Assert.That(bar.IsPlaying).IsTrue();
    }

    /// <summary>Verifies Space on the button toggles it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Space_OnTheButton_Toggles()
    {
        using var bar = Bar();
        using var driver = new ElementDriver(bar, Width, Height);
        driver.Host.Focus(bar.Children[PlayChild]);

        var used = driver.Key(Key.Space);

        await Assert.That(used).IsTrue();
        await Assert.That(bar.IsPlaying).IsTrue();
    }

    /// <summary>Verifies the button is named and drawn for what pressing it does.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PlayButton_ShowsWhatPressingItDoes()
    {
        using var bar = Bar();
        var button = (ToolButton)bar.Children[PlayChild];
        var pausedName = button.SpokenName;
        var pausedIcon = button.Icon;

        bar.IsPlaying = true;

        await Assert.That(pausedName).IsEqualTo("Play");
        await Assert.That(((MediaGlyph)pausedIcon!).IsPause).IsFalse();
        await Assert.That(button.SpokenName).IsEqualTo("Pause");
        await Assert.That(button.ToolTip).IsEqualTo("Pause");
        await Assert.That(((MediaGlyph)button.Icon!).IsPause).IsTrue();
    }

    /// <summary>Verifies the words can be changed, and a missing word is empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Texts_CanBeChanged()
    {
        using var bar = Bar();
        var button = (ToolButton)bar.Children[PlayChild];
        var seek = (Canvas)bar.Children[SeekChild];

        bar.PlayText = "Lire";
        bar.SeekText = "Chercher";
        var buttonName = button.SpokenName;
        var seekName = seek.Label;
        bar.PlayText = null!;
        bar.PauseText = null!;
        bar.SeekText = null!;
        bar.OfText = null!;

        await Assert.That(buttonName).IsEqualTo("Lire");
        await Assert.That(seekName).IsEqualTo("Chercher");
        await Assert.That(bar.PlayText).IsEmpty();
        await Assert.That(bar.PauseText).IsEmpty();
        await Assert.That(bar.SeekText).IsEmpty();
        await Assert.That(bar.OfText).IsEmpty();
        await Assert.That(seek.Label).IsEmpty();
    }

    /// <summary>Verifies the time reads position then duration.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TimeText_ReadsPositionOfDuration()
    {
        using var bar = Bar();

        await Assert.That(bar.TimeText).IsEqualTo("1:23 of 4:56");
        await Assert.That(((Label)bar.Children[TimeChild]).Text).IsEqualTo("1:23 of 4:56");
    }

    /// <summary>Verifies the time is written again only when a whole second changes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TimeText_ChangesOnlyOnWholeSeconds()
    {
        using var bar = Bar();
        var before = bar.TimeText;

        bar.Position = TimeSpan.FromSeconds(PlaceSeconds + Half);
        var sameSecond = bar.TimeText;
        bar.Position = TimeSpan.FromSeconds(PlaceSeconds + 1);

        await Assert.That(sameSecond).IsSameReferenceAs(before);
        await Assert.That(bar.TimeText).IsEqualTo("1:24 of 4:56");
    }

    /// <summary>Verifies a media of an hour or more shows hours in both times.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TimeText_OfAnHour_ShowsHours()
    {
        using var bar = Bar();

        bar.Duration = TimeSpan.FromSeconds(LongSeconds);

        await Assert.That(bar.TimeText).IsEqualTo("0:01:23 of 1:04:56");
    }

    /// <summary>Verifies the time shows only the position while the duration is not known.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TimeText_WithUnknownDuration_ShowsThePosition()
    {
        using var bar = new MediaBar { Position = TimeSpan.FromSeconds(PlaceSeconds) };

        await Assert.That(bar.TimeText).IsEqualTo("1:23");
    }

    /// <summary>
    /// Verifies a duration under a second still shows both times. The fuzz tests found the time kept as it was when the whole seconds
    /// of the duration did not change, which a duration going from not known to half a second does not.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TimeText_WithADurationUnderASecond_ShowsBothTimes()
    {
        using var bar = new MediaBar { Duration = TimeSpan.FromSeconds(Half) };

        await Assert.That(bar.TimeText).IsEqualTo("0:00 of 0:00");
    }

    /// <summary>Verifies the word between the times can be changed or left out.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TimeText_FollowsTheOfText()
    {
        using var bar = Bar();

        bar.OfText = "/";
        var slash = bar.TimeText;
        bar.OfText = string.Empty;

        await Assert.That(slash).IsEqualTo("1:23 / 4:56");
        await Assert.That(bar.TimeText).IsEqualTo("1:23 4:56");
    }

    /// <summary>Verifies Space on the seek bar plays and pauses.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Space_OnTheSeekBar_Toggles()
    {
        using var bar = Bar();
        using var driver = new ElementDriver(bar, Width, Height);
        driver.Host.Focus(bar.Children[SeekChild]);

        var first = driver.Key(Key.Space);
        var playing = bar.IsPlaying;
        _ = driver.Key(Key.Space);

        await Assert.That(first).IsTrue();
        await Assert.That(playing).IsTrue();
        await Assert.That(bar.IsPlaying).IsFalse();
    }

    /// <summary>Verifies Right and Left seek by the step, kept within the ends.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Arrows_SeekByTheStep()
    {
        using var bar = Bar();
        bar.StepSeconds = StepSeconds;
        using var driver = new ElementDriver(bar, Width, Height);
        driver.Host.Focus(bar.Children[SeekChild]);

        _ = driver.Key(Key.Right);
        var forward = bar.Position;
        _ = driver.Key(Key.Left);
        _ = driver.Key(Key.Left);
        var back = bar.Position;
        bar.Position = TimeSpan.Zero;
        var before = driver.Key(Key.Left);

        await Assert.That(forward).IsEqualTo(TimeSpan.FromSeconds(PlaceSeconds + StepSeconds));
        await Assert.That(back).IsEqualTo(TimeSpan.FromSeconds(PlaceSeconds - StepSeconds));
        await Assert.That(before).IsTrue();
        await Assert.That(bar.Position).IsEqualTo(TimeSpan.Zero);
    }

    /// <summary>Verifies a step that is not a useful number seeks by 5 seconds.</summary>
    /// <param name="step">The step.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0.0)]
    [Arguments(-3.0)]
    [Arguments(double.NaN)]
    [Arguments(double.PositiveInfinity)]
    public async Task Arrows_WithAStepThatIsNotUseful_SeekByFive(double step)
    {
        using var bar = Bar();
        bar.StepSeconds = step;

        _ = ElementMediaBars.Key(bar, Key.Right);

        await Assert.That(bar.Position).IsEqualTo(TimeSpan.FromSeconds(PlaceSeconds + DefaultStepSeconds));
    }

    /// <summary>Verifies Home and End go to the ends.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HomeAndEnd_GoToTheEnds()
    {
        using var bar = Bar();

        var end = ElementMediaBars.Key(bar, Key.End);
        var last = bar.Position;
        var home = ElementMediaBars.Key(bar, Key.Home);

        await Assert.That(end).IsTrue();
        await Assert.That(last).IsEqualTo(bar.Duration);
        await Assert.That(home).IsTrue();
        await Assert.That(bar.Position).IsEqualTo(TimeSpan.Zero);
    }

    /// <summary>Verifies keys other than the bar's are not used, and the seek keys are not used while the duration is not known.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OtherKeys_AreNotUsed()
    {
        using var bar = Bar();
        using var unknown = new MediaBar();

        await Assert.That(ElementMediaBars.Key(bar, Key.A)).IsFalse();
        await Assert.That(ElementMediaBars.Key(unknown, Key.Right)).IsFalse();
        await Assert.That(ElementMediaBars.Key(unknown, Key.Space)).IsTrue();
    }

    /// <summary>Verifies every key there is, apart from the ones the bar takes, is left for others.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EveryOtherKey_IsNotUsed()
    {
        using var bar = Bar();
        Key[] taken = [Key.Space, Key.Enter, Key.Left, Key.Right, Key.Home, Key.End, Key.Up, Key.Down];

        foreach (var key in Enum.GetValues<Key>().Except(taken))
        {
            await Assert.That(ElementMediaBars.Key(bar, key)).IsFalse();
        }
    }

    /// <summary>Verifies a press on the seek bar seeks to where it was, and a drag follows the pointer until release.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Press_AndDrag_SeekToThePointer()
    {
        using var bar = Bar();
        using var driver = new ElementDriver(bar, Width, Height);
        driver.Paint();
        var seek = bar.Children[SeekChild];
        var look = driver.Host.Look;
        var first = ColumnAt(seek, Quarter);
        var second = ColumnAt(seek, ThreeQuarters);
        var y = (int)ElementDriver.MiddleY(seek);
        var seen = new List<TimeSpan>();
        using var seeks = bar.PositionChanged.SubscribeSafe(seen.Add);

        var pressed = driver.Down(first, y);
        var held = driver.Host.Pressed;
        var dragged = driver.Send(WindowEventKind.PointerMoved, second, y, (uint)PointerButtons.Left, KeyModifiers.None);
        var released = driver.Up(second, y);
        _ = driver.Send(WindowEventKind.PointerMoved, first, y, (uint)PointerButtons.Left, KeyModifiers.None);

        await Assert.That(pressed).IsTrue();
        await Assert.That(held).IsSameReferenceAs(seek);
        await Assert.That(dragged).IsTrue();
        await Assert.That(released).IsTrue();
        await Assert.That(seen).IsEquivalentTo([At(look, seek, first), At(look, seek, second)]);
        await Assert.That(bar.IsPlaying).IsFalse();
    }

    /// <summary>Verifies a move without the button down lets go of the bar instead of seeking.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Move_WithoutTheButton_LetsGo()
    {
        using var bar = Bar();
        using var driver = new ElementDriver(bar, Width, Height);
        driver.Paint();
        var seek = bar.Children[SeekChild];
        var y = (int)ElementDriver.MiddleY(seek);
        var x = ColumnAt(seek, Quarter);
        _ = driver.Down(x, y);
        var held = bar.Position;

        _ = driver.Move(x + x, y);

        await Assert.That(bar.IsSeeking).IsFalse();
        await Assert.That(bar.Position).IsEqualTo(held);
        await Assert.That(ElementMediaBars.Handle(bar, driver.Host.Look, new(WindowEventKind.PointerUp, x, y, (uint)PointerButtons.Left, 0), seek.Bounds)).IsFalse();
    }

    /// <summary>Verifies a press does not seek before the bar is first drawn, while the duration is not known, or with another button.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Press_WhereItCannotSeek_DoesNothing()
    {
        using var bar = Bar();
        using var unknown = new MediaBar();
        using var driver = new ElementDriver(bar, Width, Height);
        var seek = bar.Children[SeekChild];
        var x = ColumnAt(seek, Quarter);
        var y = (int)ElementDriver.MiddleY(seek);
        var content = ((Canvas)seek).Content!;

        var undrawn = content.Handle(new(WindowEventKind.PointerDown, x, y, (uint)PointerButtons.Left, 0), seek.Bounds);
        driver.Paint();
        var right = content.Handle(new(WindowEventKind.PointerDown, x, y, (uint)PointerButtons.Right, 0), seek.Bounds);
        var noDuration = ElementMediaBars.Handle(unknown, driver.Host.Look, new(WindowEventKind.PointerDown, x, y, (uint)PointerButtons.Left, 0), seek.Bounds);

        await Assert.That(undrawn).IsFalse();
        await Assert.That(right).IsFalse();
        await Assert.That(noDuration).IsFalse();
        await Assert.That(bar.Position).IsEqualTo(TimeSpan.FromSeconds(PlaceSeconds));
    }

    /// <summary>Verifies the seek bar takes no other kind of event, whatever its number.</summary>
    /// <param name="kind">The kind of event.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(WindowEventKind.None)]
    [Arguments(WindowEventKind.KeyUp)]
    [Arguments(WindowEventKind.Scrolled)]
    [Arguments(WindowEventKind.TextInput)]
    [Arguments(WindowEventKind.PointerLeft)]
    public async Task OtherEvents_AreNotUsed(WindowEventKind kind)
    {
        using var bar = Bar();

        await Assert.That(ElementMediaBars.Handle(bar, null, new(kind, 0, 0, (uint)Key.Space, 0), default)).IsFalse();
    }

    /// <summary>Verifies a drag the content has no look for, which only a held bar without a frame can be, is not followed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Drag_WithoutAFrame_IsNotFollowed()
    {
        using var bar = Bar();
        var content = ((Canvas)bar.Children[SeekChild]).Content!;
        bar.IsSeeking = true;

        var moved = content.Handle(new(WindowEventKind.PointerMoved, 0, 0, (uint)PointerButtons.Left, 0), default);

        await Assert.That(moved).IsFalse();
    }

    /// <summary>Verifies the seek bar fills the room between the button and the time, drawn as a slider.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Layout_GivesTheSeekBarTheSpareRoom()
    {
        using var bar = Bar();
        using var driver = new ElementDriver(bar, Width, Height);
        var play = bar.Children[PlayChild].Bounds;
        var seek = bar.Children[SeekChild].Bounds;
        var time = bar.Children[TimeChild].Bounds;

        await Assert.That(seek.X).IsGreaterThanOrEqualTo(play.Right);
        await Assert.That(time.X).IsGreaterThanOrEqualTo(seek.Right);
        await Assert.That(seek.Width).IsGreaterThan(play.Width + time.Width);
        await Assert.That(ElementKinds.Measure(driver.Host.Look, bar.Children[SeekChild])).IsEqualTo(SliderPainter.Measure(driver.Host.Look));
    }

    /// <summary>Verifies a canvas that is not the bar's seek bar keeps the size and reading of any canvas.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OtherCanvas_IsNotASeekBar()
    {
        using var bar = Bar();
        var other = new Canvas();
        bar.Add(other);
        using var driver = new ElementDriver(bar, Width, Height);

        await Assert.That(ElementKinds.Measure(driver.Host.Look, other)).IsEqualTo(ElementCanvases.Measure(driver.Host.Look));
        await Assert.That(ElementMediaBars.ValueOf(other)).IsNull();
        await Assert.That(ElementMediaBars.ValueOf(bar)).IsNull();
        await Assert.That(ElementMediaBars.RoleOf(other)).IsNull();
    }

    /// <summary>Verifies the seek bar is drawn filled to the position, and fades while disabled.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Paint_FillsTheGrooveToThePosition()
    {
        using var bar = Bar();
        using var driver = new ElementDriver(bar, Width, Height);
        var seek = bar.Children[SeekChild];
        var x = ColumnAt(seek, Tenth);
        var y = (int)ElementDriver.MiddleY(seek);
        bar.Position = TimeSpan.Zero;
        driver.Paint();
        var empty = driver.Frame.Pixel(x, y);
        bar.Position = bar.Duration;
        driver.Paint();
        var full = driver.Frame.Pixel(x, y);
        bar.IsEnabled = false;
        driver.Paint();
        var faded = driver.Frame.Pixel(x, y);

        await Assert.That(full).IsNotEqualTo(empty);
        await Assert.That(faded).IsNotEqualTo(full);
    }

    /// <summary>Verifies the seek bar is drawn while held and while it has the keyboard.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Paint_ShowsTheHandleHeldAndFocused()
    {
        using var bar = Bar();
        using var driver = new ElementDriver(bar, Width, Height);
        var seek = bar.Children[SeekChild];
        var handle = SliderPainter.HandleBounds(driver.Host.Look, seek.Bounds, bar.Fraction);
        var x = (int)(handle.X + (handle.Width * Half));
        var y = (int)(handle.Y + 1 + driver.Host.Look.Metrics.Line);
        driver.Paint();
        var rest = driver.Frame.Pixel(x, y);
        driver.Host.Focus(seek);
        driver.Paint();
        var focused = driver.Frame.Pixel(x, y);
        bar.IsSeeking = true;
        driver.Paint();
        var held = driver.Frame.Pixel(x, y);

        await Assert.That(rest).IsNotEqualTo(0U);
        await Assert.That(new[] { rest, focused, held }.Distinct().Count()).IsGreaterThanOrEqualTo(1 + 1);
    }

    /// <summary>Verifies the button's glyph is a triangle while paused and two bars while playing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Glyph_IsATriangleThenTwoBars()
    {
        using var bar = Bar();
        using var driver = new ElementDriver(bar, Width, Height);
        var button = bar.Children[PlayChild].Bounds;
        var side = driver.Host.Look.Metrics.IconSize;
        var left = (int)(button.X + ((button.Width - side) * Half) + Math.Round(side * Fifth) + 1);
        var middle = (int)ElementDriver.MiddleX(bar.Children[PlayChild]);
        var y = (int)ElementDriver.MiddleY(bar.Children[PlayChild]);
        var corner = (int)button.X + 1;
        driver.Paint();
        var background = driver.Frame.Pixel(corner, (int)button.Y + 1);
        var playLeft = driver.Frame.Pixel(left, y);
        var playMiddle = driver.Frame.Pixel(middle, y);
        using var playing = Bar();
        playing.IsPlaying = true;
        using var pauseDriver = new ElementDriver(playing, Width, Height);
        pauseDriver.Paint();
        var pauseLeft = pauseDriver.Frame.Pixel(left, y);
        var pauseGap = pauseDriver.Frame.Pixel(middle, y);

        await Assert.That(playLeft).IsNotEqualTo(background);
        await Assert.That(playMiddle).IsNotEqualTo(background);
        await Assert.That(pauseLeft).IsNotEqualTo(background);
        await Assert.That(pauseGap).IsEqualTo(background);
    }

    /// <summary>Verifies readers get a tool bar of a named button, a seek slider that reads the time, and the time.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Readers_GetAToolBarWithAButtonAndASlider()
    {
        using var bar = Bar();
        using var driver = new ElementDriver(bar, Width, Height);
        using var tree = ElementAccessibility.Attach(driver.Host);
        var root = WindowContents.Content(tree);
        var button = tree.Get(root.Children[PlayChild])!;
        var seek = tree.Get(root.Children[SeekChild])!;
        driver.Host.Focus(bar.Children[SeekChild]);
        var told = new List<AccessibleChange>();
        using var changes = tree.Changes.SubscribeSafe(told.Add);
        tree.Sync();
        told.Clear();

        bar.Position = TimeSpan.FromSeconds(PlaceSeconds + 1);
        tree.Sync();

        await Assert.That(root.Role).IsEqualTo(AccessibleRole.ToolBar);
        await Assert.That(ElementKinds.Role(bar)).IsEqualTo(AccessibleRole.ToolBar);
        await Assert.That(button.Role).IsEqualTo(AccessibleRole.Button);
        await Assert.That(button.Name).IsEqualTo("Play");
        await Assert.That(button.Actions).IsEquivalentTo(ActionSets.Click);
        await Assert.That(seek.Role).IsEqualTo(AccessibleRole.Slider);
        await Assert.That(seek.Name).IsEqualTo("Seek");
        await Assert.That(seek.Description).IsEqualTo("1 minute 23 seconds of 4 minutes 56 seconds");
        await Assert.That(told.Count).IsEqualTo(0);
    }

    /// <summary>Verifies a reader is not told the time while the playing clock moves the position, however long it plays.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Readers_AreNotToldOfTheClock_WhilePlaying()
    {
        using var bar = Bar();
        bar.IsPlaying = true;
        using var driver = new ElementDriver(bar, Width, Height);
        using var tree = ElementAccessibility.Attach(driver.Host);
        driver.Host.Focus(bar.Children[SeekChild]);
        tree.Sync();
        var told = new List<AccessibleChange>();
        using var changes = tree.Changes.SubscribeSafe(told.Add);

        for (var second = 1; second <= ClockTicks; second++)
        {
            bar.Position = TimeSpan.FromSeconds(PlaceSeconds + second);
            tree.Sync();
        }

        await Assert.That(told.Count).IsEqualTo(0);
    }

    /// <summary>Verifies a reader is told when the app starts or pauses the media.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Readers_AreToldOfPlayAndPause_FromTheApp()
    {
        using var bar = Bar();
        using var driver = new ElementDriver(bar, Width, Height);
        using var tree = ElementAccessibility.Attach(driver.Host);
        driver.Host.Focus(bar.Children[SeekChild]);
        tree.Sync();
        var told = new List<AccessibleChange>();
        using var changes = tree.Changes.SubscribeSafe(told.Add);

        bar.IsPlaying = true;
        tree.Sync();
        bar.IsPlaying = false;
        tree.Sync();

        await Assert.That(told.Count).IsEqualTo(1 + 1);
        await Assert.That(told[0].Kind).IsEqualTo(AccessibleChangeKind.Value);
    }

    /// <summary>Verifies a reader is told when the user plays or pauses with Space.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Readers_AreToldOfPlayAndPause_FromSpace()
    {
        using var bar = Bar();
        using var driver = new ElementDriver(bar, Width, Height);
        using var tree = ElementAccessibility.Attach(driver.Host);
        driver.Host.Focus(bar.Children[SeekChild]);
        tree.Sync();
        var told = new List<AccessibleChange>();
        using var changes = tree.Changes.SubscribeSafe(told.Add);

        _ = driver.Key(Key.Space);
        tree.Sync();

        await Assert.That(told.Count).IsEqualTo(1);
    }

    /// <summary>Verifies a reader is told of a seek by key.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Readers_AreToldOfASeek_ByKey()
    {
        using var bar = Bar();
        using var driver = new ElementDriver(bar, Width, Height);
        using var tree = ElementAccessibility.Attach(driver.Host);
        driver.Host.Focus(bar.Children[SeekChild]);
        tree.Sync();
        var told = new List<AccessibleChange>();
        using var changes = tree.Changes.SubscribeSafe(told.Add);

        _ = driver.Key(Key.Right);
        tree.Sync();

        await Assert.That(told.Count).IsEqualTo(1);
    }

    /// <summary>Verifies a reader is told of a seek by the pointer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Readers_AreToldOfASeek_ByPointer()
    {
        using var bar = Bar();
        using var driver = new ElementDriver(bar, Width, Height);
        driver.Paint();
        using var tree = ElementAccessibility.Attach(driver.Host);
        driver.Host.Focus(bar.Children[SeekChild]);
        tree.Sync();
        var told = new List<AccessibleChange>();
        using var changes = tree.Changes.SubscribeSafe(told.Add);
        var seek = bar.Children[SeekChild];

        _ = driver.Down(ColumnAt(seek, Quarter), ElementDriver.MiddleY(seek));
        _ = driver.Up(ColumnAt(seek, Quarter), ElementDriver.MiddleY(seek));
        tree.Sync();

        await Assert.That(told.Count).IsEqualTo(1);
    }

    /// <summary>Verifies a reader is told of the seek bar when it takes focus, and that node reads the time in words.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Readers_AreToldOnFocus_WithTheTimeInWords()
    {
        using var bar = Bar();
        using var driver = new ElementDriver(bar, Width, Height);
        using var tree = ElementAccessibility.Attach(driver.Host);
        var told = new List<AccessibleChange>();
        using var changes = tree.Changes.SubscribeSafe(told.Add);

        driver.Host.Focus(bar.Children[SeekChild]);
        tree.Sync();

        await Assert.That(told.Count).IsEqualTo(1);
        await Assert.That(told[0].Kind).IsEqualTo(AccessibleChangeKind.Focus);
        await Assert.That(told[0].Current!.Description).IsEqualTo("1 minute 23 seconds of 4 minutes 56 seconds");
    }

    /// <summary>Verifies the time in words keeps up with the playing clock when a reader asks, though it is not spoken unasked.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Readers_AskingForTheValue_GetTheCurrentTime()
    {
        using var bar = Bar();
        bar.IsPlaying = true;
        using var driver = new ElementDriver(bar, Width, Height);
        using var tree = ElementAccessibility.Attach(driver.Host);
        var root = WindowContents.Content(tree);

        bar.Position = TimeSpan.FromSeconds(PlaceSeconds + 1);

        await Assert.That(tree.Get(root.Children[SeekChild])!.Description).IsEqualTo("1 minute 24 seconds of 4 minutes 56 seconds");
    }

    /// <summary>Verifies the reader's token and words are for the seek bar only.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReaderValueAndWords_AreOnlyForTheSeekBar()
    {
        using var bar = Bar();
        using var other = new Canvas();

        await Assert.That(ElementMediaBars.ValueOf(other)).IsNull();
        await Assert.That(ElementMediaBars.DescriptionOf(other)).IsNull();
        await Assert.That(ElementMediaBars.ValueOf(bar.Children[SeekChild])).IsNotNull();
        await Assert.That(ElementMediaBars.DescriptionOf(bar.Children[PlayChild])).IsNull();
    }

    /// <summary>Verifies the time in words, with the bar's words for the units.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SpokenTime_UsesTheUnitWords()
    {
        using var bar = new MediaBar { Duration = TimeSpan.FromSeconds(LongSeconds), Position = TimeSpan.FromSeconds(HourSeconds + MinuteSeconds + 1) };
        var plain = bar.SpokenTime;
        bar.HourText = "heure";
        bar.MinuteText = "minute";
        bar.SecondText = null!;
        bar.OfText = "sur";

        await Assert.That(plain).IsEqualTo("1 hour 1 minute 1 second of 1 hour 4 minutes 56 seconds");
        await Assert.That(bar.SpokenTime).IsEqualTo("1 heure 1 minute 1  sur 1 heure 4 minutes 56 s");
    }

    /// <summary>Verifies the time in words has only the position while the duration is not known.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SpokenTime_WithUnknownDuration_IsThePosition()
    {
        using var bar = new MediaBar { Position = TimeSpan.FromSeconds(PlaceSeconds) };

        await Assert.That(bar.SpokenTime).IsEqualTo("1 minute 23 seconds");
    }

    /// <summary>Verifies the time label is as wide as the longest time from the first to the last tick, so nothing in the bar moves.</summary>
    /// <param name="seconds">The seconds of the media.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(LengthSeconds)]
    [Arguments(TwelveMinutes)]
    [Arguments(LongSeconds)]
    public async Task Layout_DoesNotMove_WhilePositionTicks(int seconds)
    {
        using var bar = new MediaBar { Duration = TimeSpan.FromSeconds(seconds) };
        using var driver = new ElementDriver(bar, Width, Height, new ProportionalDigitTextPainter());
        var time = bar.Children[TimeChild];
        var seek = bar.Children[SeekChild];
        var timeBox = time.Bounds;
        var seekBox = seek.Bounds;
        var moved = 0;

        for (var second = 0; second <= seconds; second += 1 + (seconds / Samples))
        {
            bar.Position = TimeSpan.FromSeconds(second);
            driver.Layout();
            moved += time.Bounds == timeBox && seek.Bounds == seekBox ? 0 : 1;
        }

        await Assert.That(moved).IsEqualTo(0);
    }

    /// <summary>Verifies a duration that is not known leaves the label as wide as the position, and a known one then widens it to the template.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Layout_WithUnknownDuration_FollowsThePosition()
    {
        using var bar = new MediaBar();
        using var driver = new ElementDriver(bar, Width, Height, new ProportionalDigitTextPainter());
        var time = (Label)bar.Children[TimeChild];
        var empty = time.WidthTemplate;
        bar.Duration = TimeSpan.FromSeconds(LengthSeconds);
        var known = time.WidthTemplate;
        bar.Duration = TimeSpan.Zero;

        await Assert.That(empty).IsEmpty();
        await Assert.That(known).IsEqualTo("4:56 of 4:56");
        await Assert.That(time.WidthTemplate).IsEmpty();
    }

    /// <summary>Verifies the template follows the word between the times.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Template_FollowsTheOfText()
    {
        using var bar = Bar();
        var time = (Label)bar.Children[TimeChild];

        bar.OfText = "/";

        await Assert.That(time.WidthTemplate).IsEqualTo("4:56 / 4:56");
    }

    /// <summary>Verifies disposing the bar completes its signals and lets go of its children, and does so once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_CompletesTheSignals()
    {
        var bar = Bar();
        var completed = 0;
        using var seeks = bar.PositionChanged.SubscribeSafe(static _ => { }, static _ => { }, () => completed++);
        using var toggles = bar.IsPlayingChanged.SubscribeSafe(static _ => { }, static _ => { }, () => completed++);

        bar.Dispose();
        bar.Dispose();

        await Assert.That(completed).IsEqualTo(1 + 1);
    }

    /// <summary>Makes a bar of 4:56 at 1:23.</summary>
    /// <returns>The bar.</returns>
    private static MediaBar Bar() => new() { Duration = TimeSpan.FromSeconds(LengthSeconds), Position = TimeSpan.FromSeconds(PlaceSeconds) };

    /// <summary>Gets the column a share of the way across an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="share">The share, from 0 to 1.</param>
    /// <returns>The column.</returns>
    private static int ColumnAt(IElement element, double share) => (int)(element.Bounds.X + (element.Bounds.Width * share));

    /// <summary>Gets the position a press at a column seeks to.</summary>
    /// <param name="look">The look.</param>
    /// <param name="seek">The seek bar.</param>
    /// <param name="x">The column.</param>
    /// <returns>The position.</returns>
    private static TimeSpan At(ControlLook look, IElement seek, int x) =>
        MediaTimes.Scale(TimeSpan.FromSeconds(LengthSeconds), SliderPainter.FractionAt(look, seek.Bounds, x));
}
