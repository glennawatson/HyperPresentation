// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Animation;
using HyperPresentation.Controls.Binding;
using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Tests;

/// <summary>Runs storyboards over a host's own clock and checks where each frame puts the elements.</summary>
public sealed class StoryboardTests
{
    /// <summary>The side of the window.</summary>
    private const int Side = 200;

    /// <summary>The height of the meter that moves.</summary>
    private const double Tall = 40;

    /// <summary>The way the tests move something, in pixels.</summary>
    private const double Far = 100;

    /// <summary>The time a track takes, in seconds.</summary>
    private const double Time = 1;

    /// <summary>The middle of it.</summary>
    private const double Middle = 0.5;

    /// <summary>A time after it.</summary>
    private const double After = 1.5;

    /// <summary>The clock when the tests start, so nothing depends on a clock that starts from nothing.</summary>
    private const double Noon = 43_200;

    /// <summary>How close a value must be.</summary>
    private const double Close = 0.000_001;

    /// <summary>The frames drawn when allocations are counted.</summary>
    private const int Frames = 50;

    /// <summary>Verifies a track starts at its first value, is half way at half time, and ends exactly at its last value.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Track_GoesFromItsFirstValueToItsLast()
    {
        using var scene = new Scene();
        using var board = new Storyboard(scene.Slide());
        var finished = 0;
        using var told = board.Finished.Subscribe(_ => finished++);

        board.Start();
        scene.DrawAt(0);
        var atStart = scene.Meter.OffsetX;
        scene.DrawAt(Middle);
        var atMiddle = scene.Meter.OffsetX;
        var moving = scene.Host.IsAnimating;
        scene.DrawAt(Time);

        await Assert.That(atStart).IsEqualTo(0);
        await Assert.That(atMiddle).IsEqualTo(Far * Middle).Within(Close);
        await Assert.That(moving).IsTrue();
        await Assert.That(scene.Meter.OffsetX).IsEqualTo(Far);
        await Assert.That(finished).IsEqualTo(1);
        await Assert.That(board.IsRunning).IsFalse();
        await Assert.That(scene.Host.IsAnimating).IsFalse();
    }

    /// <summary>Verifies an offset moves the element and where it can be pressed, and nothing beside it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Offset_MovesOnlyTheElement()
    {
        using var scene = new Scene();
        var place = scene.Meter.Bounds;
        var below = scene.Below.Bounds;

        scene.Meter.OffsetX = Far;
        scene.Meter.OffsetY = Tall;
        scene.DrawAt(0);

        await Assert.That(scene.Meter.Bounds.X).IsEqualTo(place.X + Far);
        await Assert.That(scene.Meter.Bounds.Y).IsEqualTo(place.Y + Tall);
        await Assert.That(scene.Below.Bounds).IsEqualTo(below);
    }

    /// <summary>Verifies a half solid element is drawn between itself and what is behind it, also inside another, and one that is not solid at all is not drawn.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Opacity_MixesTheElementWithWhatIsBehind()
    {
        using var scene = new Scene();
        scene.DrawAt(0);
        var solid = scene.MeterBlue();
        scene.Meter.Opacity = Middle;
        scene.DrawAt(0);
        var half = scene.MeterBlue();
        scene.Top.Opacity = Middle;
        scene.DrawAt(0);
        var quarter = scene.MeterBlue();
        scene.Meter.Opacity = 0;
        scene.DrawAt(0);
        var none = scene.MeterBlue();

        await Assert.That(none).IsEqualTo(byte.MaxValue);
        await Assert.That(half).IsBetween((byte)(solid + 1), (byte)(quarter - 1));
        await Assert.That(quarter).IsLessThan(none);
    }

    /// <summary>Verifies a share that is out of range or no number is kept sensible.</summary>
    /// <param name="asked">The opacity asked for.</param>
    /// <param name="kept">The opacity kept.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(-1.0, 0.0)]
    [Arguments(2.0, 1.0)]
    [Arguments(double.NaN, 1.0)]
    public async Task Opacity_StaysBetweenNothingAndWhole(double asked, double kept)
    {
        using var meter = new Meter { Opacity = asked, OffsetX = double.NaN, OffsetY = double.PositiveInfinity };

        await Assert.That(meter.Opacity).IsEqualTo(kept);
        await Assert.That(meter.OffsetX).IsEqualTo(0);
        await Assert.That(meter.OffsetY).IsEqualTo(0);
    }

    /// <summary>Verifies a delayed track holds its first value until its time comes, and one with no first value starts where the element is.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Delay_HoldsTheFirstValue()
    {
        using var scene = new Scene();
        scene.Meter.Opacity = Middle;
        using var board = new Storyboard(
            new AnimationTrack(scene.Meter, AnimatedProperties.OffsetY, 0) { From = Far, Delay = TimeSpan.FromSeconds(Time), Duration = TimeSpan.FromSeconds(Time) },
            new AnimationTrack(scene.Meter, AnimatedProperties.Opacity, 1) { Duration = TimeSpan.FromSeconds(Time), Easing = Easing.Linear });

        board.Start();
        scene.DrawAt(0);
        scene.DrawAt(Middle);
        var held = scene.Meter.OffsetY;
        var opacity = scene.Meter.Opacity;
        scene.DrawAt(Time + Time);

        await Assert.That(held).IsEqualTo(Far);
        await Assert.That(opacity).IsEqualTo((Middle + 1) * Middle).Within(Close);
        await Assert.That(scene.Meter.OffsetY).IsEqualTo(0);
        await Assert.That(scene.Meter.Opacity).IsEqualTo(1);
    }

    /// <summary>Verifies a run that goes back ends where it began, and one that repeats without end goes on until it is stopped, where it stays.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AutoReverse_GoesBackAndRepeats()
    {
        using var scene = new Scene();
        using var once = new Storyboard(scene.Slide()) { AutoReverse = true };
        once.Start();
        scene.DrawAt(0);
        scene.DrawAt(After);
        var back = scene.Meter.OffsetX;
        scene.DrawAt(Time + Time);
        var home = scene.Meter.OffsetX;

        using var always = new Storyboard(scene.Slide()) { Repeats = 0 };
        always.Start();
        scene.DrawAt(0);
        scene.DrawAt(Far + Middle);
        var later = scene.Meter.OffsetX;
        always.Stop();
        scene.DrawAt(Far + Time);

        await Assert.That(back).IsEqualTo(Far * Middle).Within(Close);
        await Assert.That(home).IsEqualTo(0);
        await Assert.That(once.IsRunning).IsFalse();
        await Assert.That(later).IsEqualTo(Far * Middle).Within(Close);
        await Assert.That(scene.Meter.OffsetX).IsEqualTo(later);
        await Assert.That(scene.Host.IsAnimating).IsFalse();
    }

    /// <summary>Verifies a window that asks for less motion shows the end at once, even for a storyboard that repeats without end.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReduceMotion_GoesStraightToTheEnd()
    {
        using var scene = new Scene(true);
        using var slide = new Storyboard(scene.Slide());
        using var pulse = new Storyboard(new AnimationTrack(scene.Meter, AnimatedProperties.Opacity, 0)) { AutoReverse = true, Repeats = 0 };
        slide.Start();
        pulse.Start();
        scene.DrawAt(0);

        await Assert.That(scene.Meter.OffsetX).IsEqualTo(Far);
        await Assert.That(scene.Meter.Opacity).IsEqualTo(1);
        await Assert.That(scene.Host.IsAnimating).IsFalse();
    }

    /// <summary>Verifies a storyboard started before its elements are in a window runs once they are, also when they join another tree first.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Start_BeforeAWindow_Waits()
    {
        var meter = new Meter { Height = Tall };
        var inner = new Column();
        inner.Add(meter);
        using var board = new Storyboard(new AnimationTrack(meter, AnimatedProperties.OffsetX, Far) { Duration = TimeSpan.FromSeconds(Time) });
        using var stopped = new Storyboard(new AnimationTrack(meter, AnimatedProperties.Opacity, 0));
        board.Start();
        board.Start();
        stopped.Start();
        stopped.Stop();
        var outer = new Column();
        outer.Add(inner);
        var waiting = board.IsRunning;

        using var frame = new CpuFrame(Side, Side);
        using var host = HostInput.Laid(frame, outer, Side, Side);
        host.Clock = Noon;
        HostInput.Paint(frame, host);
        host.Clock = Noon + Time;
        HostInput.Paint(frame, host);

        await Assert.That(waiting).IsTrue();
        await Assert.That(meter.OffsetX).IsEqualTo(Far);
        await Assert.That(meter.Opacity).IsEqualTo(1);
    }

    /// <summary>Verifies a storyboard ends quietly when its element leaves the window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ElementTakenOut_EndsTheRun()
    {
        using var scene = new Scene();
        using var board = new Storyboard(scene.Slide());
        var finished = 0;
        using var told = board.Finished.Subscribe(_ => finished++);
        board.Start();
        scene.DrawAt(0);
        _ = scene.Top.Remove(scene.Meter);
        scene.DrawAt(Middle);
        var running = board.IsRunning;
        scene.Meter.Dispose();

        await Assert.That(running).IsFalse();
        await Assert.That(finished).IsEqualTo(0);
    }

    /// <summary>Verifies an app can start another storyboard as one finishes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Finished_CanStartTheNext()
    {
        using var scene = new Scene();
        using var first = new Storyboard(scene.Slide());
        using var next = new Storyboard(new AnimationTrack(scene.Meter, AnimatedProperties.Width, Far) { Duration = TimeSpan.FromSeconds(Time) });
        using var chained = first.Finished.Subscribe(_ => next.Start());
        first.Start();
        scene.DrawAt(0);
        scene.DrawAt(Time);
        var started = next.IsRunning;
        scene.DrawAt(Time + Time);

        await Assert.That(started).IsTrue();
        await Assert.That(scene.Meter.Width).IsEqualTo(Far);
    }

    /// <summary>Verifies a value from a view model starts a storyboard each time it becomes true, and ends an endless one when it is false.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Follow_StartsWhenTrue()
    {
        using var scene = new Scene();
        using var board = new Storyboard(scene.Slide()) { Repeats = 0 };
        using var busy = new Signal<bool>();
        using var following = StoryboardStarts.Follow(board, busy, static _ => { });
        busy.OnNext(false);
        var before = board.IsRunning;
        busy.OnNext(true);
        busy.OnNext(true);
        var during = board.IsRunning;
        busy.OnNext(false);

        await Assert.That(before).IsFalse();
        await Assert.That(during).IsTrue();
        await Assert.That(board.IsRunning).IsFalse();
    }

    /// <summary>Verifies every easing starts at nothing, ends at the whole, and never goes back.</summary>
    /// <param name="easing">The easing.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Easing.Out)]
    [Arguments(Easing.In)]
    [Arguments(Easing.InOut)]
    [Arguments(Easing.Linear)]
    public async Task Easing_GoesForwardAllTheWay(Easing easing)
    {
        var last = StoryboardRuns.Ease(easing, 0);
        var first = last;
        var back = 0;
        for (var i = 1; i <= Side; i++)
        {
            var at = StoryboardRuns.Ease(easing, i / (double)Side);
            back += at < last ? 1 : 0;
            last = at;
        }

        await Assert.That(first).IsEqualTo(0);
        await Assert.That(last).IsEqualTo(1);
        await Assert.That(back).IsEqualTo(0);
    }

    /// <summary>Verifies a storyboard needs tracks, and cannot be started once disposed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Storyboard_RefusesWhatItCannotRun()
    {
        using var scene = new Scene();
        var board = new Storyboard(scene.Slide());
        board.Dispose();
        board.Dispose();

        await Assert.That(static () => new Storyboard()).Throws<ArgumentException>();
        await Assert.That(board.Start).Throws<ObjectDisposedException>();
    }

    /// <summary>Verifies a layout's storyboards are disposed with its top element.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TopElement_DisposesItsStoryboards()
    {
        var column = new Column();
        var board = new Storyboard(new AnimationTrack(column, AnimatedProperties.Grow, 1));
        column.ElementState.Storyboards = [board];
        column.Dispose();

        await Assert.That(board.Start).Throws<ObjectDisposedException>();
    }

    /// <summary>Verifies moving storyboards on allocates nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Advance_AllocatesNothing()
    {
        using var scene = new Scene();
        using var board = new Storyboard(scene.Slide(), new(scene.Meter, AnimatedProperties.Opacity, 0)) { Repeats = 0 };
        board.Start();
        scene.Host.Clock = Noon;
        _ = StoryboardRuns.Advance(scene.Host);
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < Frames; i++)
        {
            scene.Host.Clock = Noon + (i / (double)Frames);
            _ = StoryboardRuns.Advance(scene.Host);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        await Assert.That(allocated).IsEqualTo(0);
    }

    /// <summary>A window's tree with a meter that moves and a label below it.</summary>
    private sealed class Scene : IDisposable
    {
        /// <summary>The frame it is drawn in.</summary>
        private readonly CpuFrame _frame = new(Side, Side);

        /// <summary>Initializes a new instance of the <see cref="Scene"/> class.</summary>
        internal Scene()
            : this(false)
        {
        }

        /// <summary>Initializes a new instance of the <see cref="Scene"/> class.</summary>
        /// <param name="still">Whether the window asks for less motion.</param>
        internal Scene(bool still)
        {
            Meter.Value = 1;
            Top.Add(Meter);
            Top.Add(Below);
            Host = HostInput.Laid(_frame, Top, Side, Side);
            Host.Look = Host.Look with { ReduceMotion = still };
            DrawAt(0);
        }

        /// <summary>Gets the top of the tree.</summary>
        internal Column Top { get; } = new();

        /// <summary>Gets the meter.</summary>
        internal Meter Meter { get; } = new() { Height = Tall };

        /// <summary>Gets what is below the meter.</summary>
        internal Label Below { get; } = new() { Text = "Below" };

        /// <summary>Gets the host.</summary>
        internal ElementHost Host { get; }

        /// <inheritdoc/>
        public void Dispose()
        {
            Host.Dispose();
            Top.Dispose();
            _frame.Dispose();
        }

        /// <summary>Makes a track that slides the meter at one speed.</summary>
        /// <returns>The track.</returns>
        internal AnimationTrack Slide() =>
            new(Meter, AnimatedProperties.OffsetX, Far) { From = 0, Duration = TimeSpan.FromSeconds(Time), Easing = Easing.Linear };

        /// <summary>Draws the tree over white at a time.</summary>
        /// <param name="seconds">The time since the tests started.</param>
        internal void DrawAt(double seconds)
        {
            Host.Clock = Noon + seconds;
            using var pass = _frame.Backend.BeginFrame();
            pass.Clear(uint.MaxValue);
            ElementPainter.Paint(pass, Host);
        }

        /// <summary>Reads how much blue the middle of the meter shows, which its green has little of.</summary>
        /// <returns>The blue, from 0 to 255.</returns>
        internal byte MeterBlue()
        {
            var bounds = Meter.Bounds;
            return (byte)_frame.Pixel((int)(bounds.X + (bounds.Width * Middle)), (int)(bounds.Y + (bounds.Height * Middle)));
        }
    }
}
