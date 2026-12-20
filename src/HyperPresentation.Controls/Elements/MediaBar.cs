// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Shared;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// The play and seek bar of a video: a play or pause button, a seek bar and the time as "1:23 of 4:56". It decodes and plays nothing
/// itself: the app sets <see cref="Position"/>, <see cref="Duration"/> and <see cref="IsPlaying"/> from its player, and drives the
/// player from <see cref="IsPlayingChanged"/> and <see cref="PositionChanged"/>. Its three children are made by the bar. Space plays or
/// pauses; on the seek bar, Left and Right seek by <see cref="StepSeconds"/> and Home and End go to the ends.
/// </summary>
[DebuggerDisplay("MediaBar {Name}: {Position} of {Duration}")]
public sealed partial class MediaBar : IGenerated, IHorizontal, IComposedControl
{
    /// <summary>The seconds one arrow key seeks when none is set.</summary>
    private const double DefaultStepSeconds = 5;

    /// <summary>Signals each change of play and pause the user asks for.</summary>
    private readonly Signal<bool> _playToggled = new();

    /// <summary>Signals each seek the user makes.</summary>
    private readonly Signal<TimeSpan> _positionChanged = new();

    /// <summary>The play and pause button.</summary>
    private readonly ToolButton _play = new() { ShowText = false };

    /// <summary>The seek bar.</summary>
    private readonly Canvas _seek = new() { Role = AccessibleRole.Slider, Grow = 1 };

    /// <summary>The time.</summary>
    private readonly Label _time = new();

    /// <summary>The play triangle.</summary>
    private readonly MediaGlyph _playIcon = new(false);

    /// <summary>The pause bars.</summary>
    private readonly MediaGlyph _pauseIcon = new(true);

    /// <summary>The watch on the button's presses.</summary>
    private readonly IDisposable _playWatch;

    /// <summary>The place in the media.</summary>
    private TimeSpan _position;

    /// <summary>The words between the two times, with a space either side.</summary>
    private string _separator = " of ";

    /// <summary>The whole seconds of the position the time shows; -1 before it is first written.</summary>
    private long _shownPosition = -1;

    /// <summary>The whole seconds of the duration the time shows.</summary>
    private long _shownDuration = -1;

    /// <summary>Initializes a new instance of the <see cref="MediaBar"/> class.</summary>
    public MediaBar()
    {
        _seek.Label = SeekText;
        Add(_play);
        Add(_seek);
        Add(_time);
        _playWatch = _play.Clicked.SubscribeSafe(_ => Toggle());
        ShowPlaying();
        ShowTime(true);
        Attach();
    }

    /// <summary>Gets or sets the place in the media, kept between 0 and the duration (any time at or after 0 while the duration is unknown). Setting it from code signals nothing.</summary>
    public TimeSpan Position
    {
        get => _position;
        set
        {
            if (value == _position)
            {
                return;
            }

            _ = Place(value);
        }
    }

    /// <summary>Gets or sets the length of the media; 0 for not known, which leaves the seek bar unused. The position is kept within it.</summary>
    public TimeSpan Duration
    {
        get;
        set
        {
            var length = value < TimeSpan.Zero ? TimeSpan.Zero : value;
            if (field == length)
            {
                return;
            }

            field = length;
            _ = Place(Position);
            ShowTime(false);
            _seek.Redraw();
            ElementState.RaisePropertyChanged(this, nameof(Duration));
        }
    }

    /// <summary>Gets or sets a value indicating whether the media is playing, which the button shows as pause. Setting it from code signals nothing.</summary>
    public bool IsPlaying
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }

            field = value;
            ShowPlaying();
            Announce();
            ElementState.RaisePropertyChanged(this, nameof(IsPlaying));
        }
    }

    /// <summary>Gets or sets the seconds the arrow keys seek by; a value of 0 or less, or one that is not finite, seeks by 5.</summary>
    public double StepSeconds
    {
        get;
        set => SetValue(ref field, value);
    } = DefaultStepSeconds;

    /// <summary>Gets or sets what the button is called while it plays.</summary>
    [System.ComponentModel.Localizable(true)]
    public string PauseText
    {
        get;
        set
        {
            _ = SetValue(ref field, value ?? string.Empty);
            ShowPlaying();
        }
    } = "Pause";

    /// <summary>Gets or sets what the button is called while it is paused.</summary>
    [System.ComponentModel.Localizable(true)]
    public string PlayText
    {
        get;
        set
        {
            _ = SetValue(ref field, value ?? string.Empty);
            ShowPlaying();
        }
    } = "Play";

    /// <summary>Gets or sets what screen readers call the seek bar.</summary>
    [System.ComponentModel.Localizable(true)]
    public string SeekText
    {
        get;
        set
        {
            _ = SetValue(ref field, value ?? string.Empty);
            _seek.Label = field;
        }
    } = "Seek";

    /// <summary>Gets or sets the word between the two times, as the "of" of "1:23 of 4:56".</summary>
    [System.ComponentModel.Localizable(true)]
    public string OfText
    {
        get;
        set
        {
            _ = SetValue(ref field, value ?? string.Empty);
            _separator = field.Length == 0 ? " " : $" {field} ";
            ShowTime(true);
        }
    } = "of";

    /// <summary>Gets or sets the word for an hour in <see cref="SpokenTime"/>; an "s" is added for any number but 1.</summary>
    [System.ComponentModel.Localizable(true)]
    public string HourText
    {
        get;
        set => SetValue(ref field, value ?? string.Empty);
    } = "hour";

    /// <summary>Gets or sets the word for a minute in <see cref="SpokenTime"/>; an "s" is added for any number but 1.</summary>
    [System.ComponentModel.Localizable(true)]
    public string MinuteText
    {
        get;
        set => SetValue(ref field, value ?? string.Empty);
    } = "minute";

    /// <summary>Gets or sets the word for a second in <see cref="SpokenTime"/>; an "s" is added for any number but 1.</summary>
    [System.ComponentModel.Localizable(true)]
    public string SecondText
    {
        get;
        set => SetValue(ref field, value ?? string.Empty);
    } = "second";

    /// <summary>Gets the time in words for a screen reader, such as "1 minute 23 seconds of 4 minutes 56 seconds". It is worked out when asked for.</summary>
    public string SpokenTime => CanSeek ? string.Concat(SpokenOf(Position), _separator, SpokenOf(Duration)) : SpokenOf(Position);

    /// <summary>Gets the changes of play and pause the user asks for, with whether to play.</summary>
    public IObservable<bool> IsPlayingChanged => _playToggled;

    /// <summary>Gets the seeks the user makes, with the new position.</summary>
    public IObservable<TimeSpan> PositionChanged => _positionChanged;

    /// <summary>Gets the time as shown and read, such as "1:23 of 4:56".</summary>
    public string TimeText => _time.Text;

    /// <summary>Gets the position as a share of the duration, from 0 to 1; 0 while the duration is not known.</summary>
    public double Fraction => Duration > TimeSpan.Zero ? Math.Min(1, (double)Position.Ticks / Duration.Ticks) : 0;

    /// <summary>Gets a value indicating whether the user can seek: the duration is known.</summary>
    public bool CanSeek => Duration > TimeSpan.Zero;

    /// <summary>
    /// Gets the token a screen reader watches to know when to speak: it is replaced on play and pause and on each seek the user makes,
    /// and not when the playing clock moves the position, so a reader is not told the time every second.
    /// </summary>
    public object Announcement { get; private set; } = new();

    /// <summary>Gets how many tokens <see cref="Announcement"/> has had, counting the first.</summary>
    public long AnnouncementCount { get; private set; } = 1;

    /// <summary>Gets or sets a value indicating whether the pointer holds the seek bar.</summary>
    [System.ComponentModel.Browsable(false)]
    public bool IsSeeking { get; set; }

    /// <summary>Plays or pauses as the user would: turns <see cref="IsPlaying"/> over and signals.</summary>
    public void Toggle()
    {
        if (!IsEnabled)
        {
            return;
        }

        IsPlaying = !IsPlaying;
        _playToggled.OnNext(IsPlaying);
    }

    /// <summary>Seeks as the user would: moves to a position within the duration and signals the new position when it moved.</summary>
    /// <param name="position">The position; a time before 0 or after the duration is kept within them.</param>
    public void Seek(TimeSpan position)
    {
        if (!IsEnabled || !CanSeek || !Place(position))
        {
            return;
        }

        Announce();
        _positionChanged.OnNext(Position);
    }

    /// <summary>Gets whether a child is this bar's seek bar.</summary>
    /// <param name="child">The child.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsSeek(IElement child) => ReferenceEquals(child, _seek);

    /// <summary>Gets the seconds one arrow key seeks by.</summary>
    /// <returns>The seconds.</returns>
    public double EffectiveStep() => double.IsFinite(StepSeconds) && StepSeconds > 0 ? StepSeconds : DefaultStepSeconds;

    /// <summary>Gets a time in words, in this bar's words for the units.</summary>
    /// <param name="time">The time.</param>
    /// <returns>The words.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private string SpokenOf(TimeSpan time) => MediaTimes.Spoken(MediaTimes.WholeSeconds(time), HourText, MinuteText, SecondText);

    /// <summary>Marks a change a screen reader should announce, which is a new token for the reader to see differ.</summary>
    private void Announce()
    {
        AnnouncementCount++;
        Announcement = new();
    }

    /// <summary>Completes the element's change signals once it is disposed.</summary>
    private void Release()
    {
        _playWatch.Dispose();
        _play.Dispose();
        _seek.Dispose();
        _time.Dispose();
        _playToggled.CompleteAndDispose();
        _positionChanged.CompleteAndDispose();
    }

    /// <summary>Gives the seek bar its content, which reads and moves this bar.</summary>
    private void Attach() => _seek.Content = new MediaSeekContent(this);

    /// <summary>Keeps a position within the duration and shows it.</summary>
    /// <param name="value">The position.</param>
    /// <returns><see langword="true"/> when the position changed.</returns>
    private bool Place(TimeSpan value)
    {
        var placed = value < TimeSpan.Zero ? TimeSpan.Zero : value;
        if (Duration > TimeSpan.Zero && placed > Duration)
        {
            placed = Duration;
        }

        if (Position == placed)
        {
            return false;
        }

        _position = placed;
        ShowTime(false);
        _seek.Redraw();
        ElementState.RaisePropertyChanged(this, nameof(Position));
        return true;
    }

    /// <summary>Shows the button as play or pause, named for what pressing it does.</summary>
    private void ShowPlaying()
    {
        var name = IsPlaying ? PauseText : PlayText;
        _play.Icon = IsPlaying ? _pauseIcon : _playIcon;
        _play.AccessibleName = name;
        _play.ToolTip = name;
    }

    /// <summary>Writes the time again when its whole seconds changed, or when asked.</summary>
    /// <param name="force">Whether to write it whether or not the seconds changed.</param>
    private void ShowTime(bool force)
    {
        var position = MediaTimes.WholeSeconds(Position);

        // A duration that is known but under a second still changes the text, so an unknown one is told apart.
        var duration = CanSeek ? MediaTimes.WholeSeconds(Duration) : -1;
        if (!force && position == _shownPosition && duration == _shownDuration)
        {
            return;
        }

        var sameDuration = !force && duration == _shownDuration;
        _shownPosition = position;
        _shownDuration = duration;
        var hours = Math.Max(position, duration) >= MediaTimes.SecondsPerHour;
        Span<char> first = stackalloc char[MediaTimes.MostChars];
        var firstLength = MediaTimes.Format(first, position, hours);
        if (!CanSeek)
        {
            _time.WidthTemplate = string.Empty;
            _time.Text = first[..firstLength].ToString();
            return;
        }

        Span<char> second = stackalloc char[MediaTimes.MostChars];
        var secondLength = MediaTimes.Format(second, duration, hours);
        _time.Text = string.Concat(first[..firstLength], _separator, second[..secondLength]);

        // The position never passes the duration, so the duration written twice is the widest the text gets; it only changes with the duration.
        _time.WidthTemplate = sameDuration ? _time.WidthTemplate : string.Concat(second[..secondLength], _separator, second[..secondLength]);
    }
}
