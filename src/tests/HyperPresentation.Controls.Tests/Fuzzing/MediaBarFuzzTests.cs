// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Runs any sequence of the app's calls, keys and pointer moves on a media bar and checks it against a plain model of the position, duration, playing and signals.</summary>
public sealed class MediaBarFuzzTests
{
    /// <summary>The most steps in one run.</summary>
    private const int MostSteps = 40;

    /// <summary>The width of the seek bar the pointer steps use.</summary>
    private const int SeekWidth = 400;

    /// <summary>The height of the seek bar the pointer steps use.</summary>
    private const int SeekHeight = 32;

    /// <summary>The ticks in 10 minutes.</summary>
    private const long TenMinutes = 6_000_000_000;

    /// <summary>The ticks in a second.</summary>
    private const long Second = TimeSpan.TicksPerSecond;

    /// <summary>The keys a key step presses.</summary>
    private static readonly Key[] Keys = [Key.Right, Key.Left, Key.Home, Key.End, Key.Space, Key.A];

    /// <summary>The kinds of step.</summary>
    private enum MediaAct
    {
        /// <summary>The app sets the position.</summary>
        SetPosition = 0,

        /// <summary>The app sets the duration.</summary>
        SetDuration = 1,

        /// <summary>The user seeks to a position.</summary>
        Seek = 2,

        /// <summary>The user presses play or pause.</summary>
        Toggle = 3,

        /// <summary>The app sets whether it is playing.</summary>
        SetPlaying = 4,

        /// <summary>A key goes to the seek bar.</summary>
        Key = 5,

        /// <summary>The pointer goes down on the seek bar.</summary>
        Press = 6,

        /// <summary>The pointer moves with the button down.</summary>
        Drag = 7,

        /// <summary>The pointer moves with no button down.</summary>
        Hover = 8,

        /// <summary>The button comes up.</summary>
        Release = 9,

        /// <summary>The app enables or disables the bar.</summary>
        Enable = 10,
    }

    /// <summary>Gets the values steps take: mostly times near the ends of a few minutes, now and then the extremes.</summary>
    private static Gen<long> Values { get; } = Gen.Frequency(
        (FuzzCounts.Common, Gen.Long[-Second, TenMinutes]),
        (FuzzCounts.Rare, Gen.OneOf(long.MinValue, long.MaxValue, 0L, 1L, -1L)));

    /// <summary>Verifies any run of steps leaves the bar agreeing with the model: the position within the duration, the signals only for the user's steps, and the time matching.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySteps_AgreeWithTheModel()
    {
        using var frame = new CpuFrame(1, 1);
        var look = TestLook.For(frame.Shapes);
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, Enum.GetValues<MediaAct>().Length - 1], Values, static (act, value) => new Step((MediaAct)act, value)).Array[1, MostSteps].Sample(
            steps =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return Run(look, steps);
            },
            iter: FuzzCounts.Iterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Runs steps on a bar and on the model, and checks them after each.</summary>
    /// <param name="look">The look.</param>
    /// <param name="steps">The steps.</param>
    /// <returns><see langword="true"/> when the bar agreed throughout.</returns>
    private static bool Run(ControlLook look, Step[] steps)
    {
        using var bar = new MediaBar();
        var model = new Model();
        var seeks = new List<TimeSpan>();
        var toggles = new List<bool>();
        using var seekWatch = bar.PositionChanged.SubscribeSafe(seeks.Add);
        using var toggleWatch = bar.IsPlayingChanged.SubscribeSafe(toggles.Add);
        var bounds = new LayoutRect(0, 0, SeekWidth, SeekHeight);
        foreach (var step in steps)
        {
            if (Apply(bar, model, look, bounds, step) is false)
            {
                return false;
            }

            var agrees = bar.Position.Ticks == model.Position
                && bar.Duration.Ticks == model.Duration
                && bar.IsPlaying == model.Playing
                && bar.CanSeek == (model.Duration > 0)
                && bar.TimeText == model.Text()
                && seeks.Select(static time => time.Ticks).SequenceEqual(model.Seeks)
                && toggles.SequenceEqual(model.Toggles);
            if (!agrees)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Does a step on the bar and the model.</summary>
    /// <param name="bar">The bar.</param>
    /// <param name="model">The model.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The seek bar's box.</param>
    /// <param name="step">The step.</param>
    /// <returns>Whether what the step returned agrees with the model, or <see langword="null"/> for a step that returns nothing.</returns>
    private static bool? Apply(MediaBar bar, Model model, ControlLook look, in LayoutRect bounds, Step step)
    {
        var value = step.Value;
        switch (step.Kind)
        {
            case MediaAct.SetPosition:
            {
                bar.Position = TimeSpan.FromTicks(value);
                model.Place(value);
                return null;
            }

            case MediaAct.SetDuration:
            {
                bar.Duration = TimeSpan.FromTicks(value);
                model.Length(value);
                return null;
            }

            case MediaAct.Seek:
            {
                bar.Seek(TimeSpan.FromTicks(value));
                model.UserSeek(value);
                return null;
            }

            case MediaAct.Toggle:
            {
                bar.Toggle();
                model.Toggle();
                return null;
            }

            case MediaAct.SetPlaying:
            {
                bar.IsPlaying = (value & 1) == 0;
                model.Playing = (value & 1) == 0;
                return null;
            }

            case MediaAct.Enable:
            {
                bar.IsEnabled = (value & 1) == 0;
                model.Enabled = (value & 1) == 0;
                return null;
            }

            default:
            {
                return Interact(bar, model, look, bounds, step);
            }
        }
    }

    /// <summary>Does a key or pointer step on the bar and the model.</summary>
    /// <param name="bar">The bar.</param>
    /// <param name="model">The model.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The seek bar's box.</param>
    /// <param name="step">The step.</param>
    /// <returns>Whether what the bar returned is what the model expects.</returns>
    private static bool Interact(MediaBar bar, Model model, ControlLook look, in LayoutRect bounds, Step step)
    {
        var column = (int)Math.Abs(step.Value % SeekWidth);
        switch (step.Kind)
        {
            case MediaAct.Key:
            {
                var key = Keys[(int)Math.Abs(step.Value % Keys.Length)];
                return ElementMediaBars.Key(bar, key) == model.Key(key);
            }

            case MediaAct.Press:
            {
                var used = ElementMediaBars.Handle(bar, look, new(WindowEventKind.PointerDown, column, 0, (uint)PointerButtons.Left, 0), bounds);
                return used == model.Press(look, column);
            }

            case MediaAct.Drag:
            {
                var used = ElementMediaBars.Handle(bar, look, new(WindowEventKind.PointerMoved, column, 0, (uint)PointerButtons.Left, 0), bounds);
                return used == model.Drag(look, column);
            }

            case MediaAct.Hover:
            {
                var used = ElementMediaBars.Handle(bar, look, new(WindowEventKind.PointerMoved, column, 0, 0, 0), bounds);
                model.Seeking = false;
                return !used;
            }

            default:
            {
                var used = ElementMediaBars.Handle(bar, look, new(WindowEventKind.PointerUp, column, 0, (uint)PointerButtons.Left, 0), bounds);
                var held = model.Seeking;
                model.Seeking = false;
                return used == held;
            }
        }
    }

    /// <summary>What a media bar should be, written the plain way with ticks.</summary>
    internal sealed class Model
    {
        /// <summary>The seconds in a minute.</summary>
        private const long Minute = 60;

        /// <summary>The seconds in an hour.</summary>
        private const long Hour = 3600;

        /// <summary>The seconds an arrow key seeks by when no step is set.</summary>
        private const long DefaultStep = 5;

        /// <summary>One half.</summary>
        private const double Half = 0.5;

        /// <summary>Gets the position in ticks.</summary>
        internal long Position { get; private set; }

        /// <summary>Gets the duration in ticks.</summary>
        internal long Duration { get; private set; }

        /// <summary>Gets or sets a value indicating whether it is playing.</summary>
        internal bool Playing { get; set; }

        /// <summary>Gets or sets a value indicating whether the bar is enabled.</summary>
        internal bool Enabled { get; set; } = true;

        /// <summary>Gets or sets a value indicating whether the pointer holds the seek bar.</summary>
        internal bool Seeking { get; set; }

        /// <summary>Gets the seeks signalled, in ticks.</summary>
        internal List<long> Seeks { get; } = [];

        /// <summary>Gets the play changes signalled.</summary>
        internal List<bool> Toggles { get; } = [];

        /// <summary>Writes seconds as a clock.</summary>
        /// <param name="seconds">The seconds.</param>
        /// <param name="hours">Whether to show hours.</param>
        /// <returns>The text.</returns>
        internal static string Clock(long seconds, bool hours) => hours
            ? string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{seconds / Hour}:{seconds % Hour / Minute:D2}:{seconds % Minute:D2}")
            : string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{seconds / Minute}:{seconds % Minute:D2}");

        /// <summary>Sets the position as the app does, within a known duration.</summary>
        /// <param name="ticks">The ticks.</param>
        internal void Place(long ticks) => Position = Math.Max(0, Duration > 0 ? Math.Min(ticks, Duration) : ticks);

        /// <summary>Sets the duration, bringing the position back within it.</summary>
        /// <param name="ticks">The ticks.</param>
        internal void Length(long ticks)
        {
            Duration = Math.Max(0, ticks);
            Place(Position);
        }

        /// <summary>Seeks as the user does.</summary>
        /// <param name="ticks">The ticks.</param>
        internal void UserSeek(long ticks)
        {
            if (!Enabled || Duration <= 0)
            {
                return;
            }

            var before = Position;
            Place(ticks);
            if (Position != before)
            {
                Seeks.Add(Position);
            }
        }

        /// <summary>Plays or pauses as the user does.</summary>
        internal void Toggle()
        {
            if (!Enabled)
            {
                return;
            }

            Playing = !Playing;
            Toggles.Add(Playing);
        }

        /// <summary>Gets what a key does.</summary>
        /// <param name="key">The key.</param>
        /// <returns>Whether the key is used.</returns>
        internal bool Key(Key key)
        {
            if (key == Core.Input.Key.Space)
            {
                Toggle();
                return true;
            }

            if (Duration <= 0 || key == Core.Input.Key.A)
            {
                return false;
            }

            var step = DefaultStep * Second;
            UserSeek(key switch
            {
                Core.Input.Key.Right => (long)Int128.Min(Duration, (Int128)Position + step),
                Core.Input.Key.Left => Math.Max(0, Position - step),
                Core.Input.Key.Home => 0,
                _ => Duration,
            });
            return true;
        }

        /// <summary>Gets what a press does.</summary>
        /// <param name="look">The look.</param>
        /// <param name="column">The column.</param>
        /// <returns>Whether the press is used.</returns>
        internal bool Press(ControlLook look, int column)
        {
            if (Duration <= 0)
            {
                return false;
            }

            Seeking = true;
            UserSeek(AtColumn(look, column));
            return true;
        }

        /// <summary>Gets what a drag with the button down does.</summary>
        /// <param name="look">The look.</param>
        /// <param name="column">The column.</param>
        /// <returns>Whether the drag is used.</returns>
        internal bool Drag(ControlLook look, int column)
        {
            if (!Seeking)
            {
                return false;
            }

            UserSeek(AtColumn(look, column));
            return true;
        }

        /// <summary>Writes the time as the bar should show it.</summary>
        /// <returns>The text.</returns>
        internal string Text()
        {
            var position = Position / Second;
            var duration = Duration / Second;
            var hours = Math.Max(position, duration) >= Hour;
            return Duration > 0 ? $"{Clock(position, hours)} of {Clock(duration, hours)}" : Clock(position, hours);
        }

        /// <summary>Gets the ticks a column is, as a slider's handle centre travels the groove.</summary>
        /// <param name="look">The look.</param>
        /// <param name="column">The column.</param>
        /// <returns>The ticks.</returns>
        private long AtColumn(ControlLook look, int column)
        {
            double travel = SeekWidth - look.Metrics.HandleSize;
            var share = Math.Clamp((column - (look.Metrics.HandleSize * Half)) / travel, 0, 1);
            return (long)(share * Duration);
        }
    }

    /// <summary>One step: what happens and the number it uses.</summary>
    /// <param name="Kind">What happens.</param>
    /// <param name="Value">The number: ticks, a key's place, or a column.</param>
    private sealed record Step(MediaAct Kind, long Value);
}
