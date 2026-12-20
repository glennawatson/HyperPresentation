// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Shared;
using HyperPresentation.Windowing.Rendering;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Plays a video or sound file: the picture, the sound and a <see cref="MediaBar"/> to play, pause and seek. HyperCodecs reads the file
/// on a worker, and the picture reaches the window's render backend once for each frame. The sound plays through the system's output
/// and the picture follows what is heard. Set <see cref="Source"/> to a path, or call <see cref="Load(Stream)"/>. With the window's
/// reduce motion setting on, <see cref="AutoPlay"/> shows the first picture and waits for the user to press play. Space plays or pauses,
/// Left and Right seek, Home and End go to the ends, Up and Down change the volume, M mutes and F takes the window full screen.
/// </summary>
[DebuggerDisplay("MediaPlayer {Name}: {Source}")]
public sealed partial class MediaPlayer : IGenerated, IComposedControl
{
    /// <summary>The volume one press of an arrow key moves.</summary>
    private const double VolumeStep = 0.1;

    /// <summary>The latest place a step goes to, about thirty years in, so a step by any number of seconds stays within a time span.</summary>
    private const double LongestPlaceSeconds = 1_000_000_000;

    /// <summary>Signals each change of play and pause the user asks for.</summary>
    private readonly Signal<bool> _playToggled = new();

    /// <summary>Signals each seek the user makes.</summary>
    private readonly Signal<TimeSpan> _positionChanged = new();

    /// <summary>Signals each time the media plays to its end.</summary>
    private readonly Signal<RxVoid> _ended = new();

    /// <summary>Signals each time the media cannot be opened or played, with why.</summary>
    private readonly Signal<string> _failed = new();

    /// <summary>Signals each change of <see cref="ActiveAcceleration"/>.</summary>
    private readonly Signal<Acceleration> _accelerationChanged = new();

    /// <summary>The picture area, which takes the keyboard.</summary>
    private readonly Canvas _picture = new() { Role = AccessibleRole.Image, IsFocusable = true, Grow = 1 };

    /// <summary>The play and seek bar.</summary>
    private readonly MediaBar _bar = new();

    /// <summary>The settings the playback worker reads.</summary>
    private readonly MediaControls _controls = new();

    /// <summary>The watches on the bar's presses.</summary>
    private readonly MultipleDisposable _watches = [];

    /// <summary>Opens the media on the worker, or <see langword="null"/> when there is none to open.</summary>
    private Func<MediaSettings, VideoPresentation, MediaClock, MediaStreams>? _opener;

    /// <summary>The stream the media is read from, until the media is open and owns it.</summary>
    private Stream? _stream;

    /// <summary>What the worker tells this player, or <see langword="null"/> before the media is opened.</summary>
    private MediaMailbox? _mailbox;

    /// <summary>The media that plays, or <see langword="null"/> before it is opened.</summary>
    private MediaSession? _session;

    /// <summary>Whether the user asked for the media to play.</summary>
    private bool _playing;

    /// <summary>Whether the media played to its end and has not moved since.</summary>
    private bool _atEnd;

    /// <summary>The place the media starts at once it is open, in seconds.</summary>
    private double _startAt;

    /// <summary>The volume from 0 to 1.</summary>
    private double _volume = 1;

    /// <summary>The words the state is read in.</summary>
    private string _stateWords = string.Empty;

    /// <summary>Initializes a new instance of the <see cref="MediaPlayer"/> class.</summary>
    public MediaPlayer()
    {
        Add(_picture);
        Add(_bar);
        ShowState();
        Attach();
    }

    /// <summary>Gets or sets the path of the media file; empty for none. The file is opened when the player is first drawn, or at once when it already is.</summary>
    public string Source
    {
        get;
        set
        {
            var path = value ?? string.Empty;
            if (string.Equals(field, path, StringComparison.Ordinal))
            {
                return;
            }

            field = path;
            Close();
            if (path.Length > 0)
            {
                Begin(path, MediaStreams.Open);
            }

            ElementState.RaisePropertyChanged(this, nameof(Source));
        }
    } = string.Empty;

    /// <summary>Gets or sets a value indicating whether the media plays as soon as it is open. With the window's reduce motion setting on it only shows the first picture.</summary>
    public bool AutoPlay
    {
        get;
        set => SetValue(ref field, value);
    }

    /// <summary>Gets or sets a value indicating whether the media starts again when it ends.</summary>
    public bool Loop
    {
        get;
        set
        {
            _ = SetValue(ref field, value);
            _controls.SetLoop(value);
        }
    }

    /// <summary>Gets or sets the volume from 0 to 1; a value outside that is kept inside it, and one that is not a number is 1.</summary>
    [Range(0.0, 1.0)]
    public double Volume
    {
        get => _volume;
        set
        {
            _ = SetValue(ref _volume, double.IsNaN(value) ? 1 : Math.Clamp(value, 0, 1));
            ShowGain();
        }
    }

    /// <summary>Gets or sets a value indicating whether the sound is silent. The volume is kept.</summary>
    public bool Muted
    {
        get;
        set
        {
            _ = SetValue(ref field, value);
            ShowGain();
        }
    }

    /// <summary>
    /// Gets or sets where the pictures are decoded and shown. <see cref="Acceleration.Auto"/> follows the system and the window's render
    /// backend. A change applies to the next media opened. <see cref="ActiveAcceleration"/> says what is in use.
    /// </summary>
    public Acceleration Acceleration
    {
        get;
        set => SetValue(ref field, value);
    }

    /// <summary>
    /// Gets the acceleration in use: <see cref="Acceleration.Gpu"/> when the pictures decode on hardware and show through a GPU render
    /// backend, otherwise <see cref="Acceleration.Cpu"/>.
    /// </summary>
    public Acceleration ActiveAcceleration
    {
        get;
        private set => SetValue(ref field, value);
    } = Acceleration.Cpu;

    /// <summary>Gets why <see cref="ActiveAcceleration"/> is not the one asked for, in plain words, or empty.</summary>
    public string AccelerationReason
    {
        get;
        private set => SetValue(ref field, value);
    } = string.Empty;

    /// <summary>Gets the length of the media, or zero when it is not open or does not say.</summary>
    public TimeSpan Duration
    {
        get => _bar.Duration;
        private set => ElementChanges.Value(this, _bar.Duration, value, static (e, v) => e._bar.Duration = v);
    }

    /// <summary>Gets or sets the place in the media. Setting it goes there; the place is kept between 0 and the duration.</summary>
    public TimeSpan Position
    {
        get => _bar.Position;
        set => SeekTo(value, false);
    }

    /// <summary>Gets or sets a value indicating whether the media plays. Setting it plays or pauses.</summary>
    public bool IsPlaying
    {
        get => _playing;
        set => Playing(value, false);
    }

    /// <summary>Gets a value indicating whether the player waits for a picture, as it does while it opens the media or seeks.</summary>
    public bool IsBuffering
    {
        get;
        private set => SetValue(ref field, value);
    }

    /// <summary>Gets what went wrong in plain words when the media could not be opened or played, or empty.</summary>
    public string Error
    {
        get;
        private set => SetValue(ref field, value);
    } = string.Empty;

    /// <summary>Gets the changes of play and pause the user asks for, with whether to play.</summary>
    public IObservable<bool> IsPlayingChanged => _playToggled;

    /// <summary>Gets the seeks the user makes, with the new position.</summary>
    public IObservable<TimeSpan> PositionChanged => _positionChanged;

    /// <summary>Gets the times the media plays to its end.</summary>
    public IObservable<RxVoid> Ended => _ended;

    /// <summary>Gets the times the media cannot be opened or played, with why.</summary>
    public IObservable<string> Failed => _failed;

    /// <summary>Gets the changes of <see cref="ActiveAcceleration"/>.</summary>
    public IObservable<Acceleration> AccelerationChanged => _accelerationChanged;

    /// <summary>Gets or sets what screen readers call the video.</summary>
    [System.ComponentModel.Localizable(true)]
    public string Description
    {
        get;
        set
        {
            _ = SetValue(ref field, value ?? string.Empty);
            _picture.Label = field;
        }
    } = "Video";

    /// <summary>Gets or sets the word for the state while the media plays.</summary>
    [System.ComponentModel.Localizable(true)]
    public string PlayingText
    {
        get;
        set
        {
            _ = SetValue(ref field, value ?? string.Empty);
            ShowState();
        }
    } = "Playing";

    /// <summary>Gets or sets the word for the state while the media is paused.</summary>
    [System.ComponentModel.Localizable(true)]
    public string PausedText
    {
        get;
        set
        {
            _ = SetValue(ref field, value ?? string.Empty);
            ShowState();
        }
    } = "Paused";

    /// <summary>Gets or sets the word for the state while the player waits for a picture.</summary>
    [System.ComponentModel.Localizable(true)]
    public string BufferingText
    {
        get;
        set
        {
            _ = SetValue(ref field, value ?? string.Empty);
            ShowState();
        }
    } = "Loading";

    /// <summary>Gets or sets the word for the state once the media has ended.</summary>
    [System.ComponentModel.Localizable(true)]
    public string EndedText
    {
        get;
        set
        {
            _ = SetValue(ref field, value ?? string.Empty);
            ShowState();
        }
    } = "Ended";

    /// <summary>Gets the play and seek bar, whose words and seek step can be set.</summary>
    public MediaBar Bar => _bar;

    /// <summary>Gets the state in words for a screen reader, such as "Paused" or the error: it names the state and not the time, so a reader is not told the time every second.</summary>
    public string StateText => Error.Length > 0 ? Error : _stateWords;

    /// <summary>Gets the picture the media shows.</summary>
    public VideoPresentation? Video { get; private set; }

    /// <summary>Gets the size of the picture, or the empty size before the first one.</summary>
    public SurfaceSize VideoSize { get; private set; }

    /// <summary>
    /// Gets the token a screen reader watches to know when to speak: it is replaced on play, pause, seek, waiting, the end and an error,
    /// and not while the clock moves the place.
    /// </summary>
    public object Announcement { get; private set; } = new();

    /// <summary>Gets the media's own session, for tests to wait on.</summary>
    public MediaSession? Session => _session;

    /// <summary>Gets the task that ends once the worker of the media last closed has let go of it; on Windows the file stays locked until then.</summary>
    public Task Closing { get; private set; } = Task.CompletedTask;

    /// <summary>Gets or sets where delays and the clock come from; the tests give a clock they move by hand.</summary>
    [System.ComponentModel.Browsable(false)]
    public TimeProvider Time
    {
        get;
        set => field = value ?? TimeProvider.System;
    } = TimeProvider.System;

    /// <summary>Gets or sets the context the worker's news is posted to, or <see langword="null"/> for the context of the thread that opens the media.</summary>
    [System.ComponentModel.Browsable(false)]
    public SynchronizationContext? Marshal { get; set; }

    /// <summary>Opens media from a stream, in place of <see cref="Source"/>. The player owns the stream and closes it when the media is closed.</summary>
    /// <param name="stream">The media, which can seek.</param>
    public void Load(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        Source = string.Empty;
        Close();
        _stream = stream;
        Begin(stream, MediaStreams.Open);
    }

    /// <summary>Plays from where the media is, or from the start when it has ended.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Play() => Playing(true, false);

    /// <summary>Stops where the media is.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Pause() => Playing(false, false);

    /// <summary>Goes to a place in the media.</summary>
    /// <param name="position">The place; a time before 0 or after the duration is kept within them.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Seek(TimeSpan position) => SeekTo(position, false);

    /// <summary>Opens the media the first time the player is drawn in a window, when a source set before that waited for it. A player in no window opens nothing.</summary>
    public void OpenWaiting()
    {
        if (_session is null && _opener is not null && ElementChanges.Owner(this) is not null)
        {
            Open();
        }
    }

    /// <summary>Gets whether a child is the picture area.</summary>
    /// <param name="child">The child.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsPicture(IElement child) => ReferenceEquals(child, _picture);

    /// <summary>Plays or pauses as the user would.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Toggle() => Playing(!_playing, true);

    /// <summary>Seeks as the user would, by a number of seconds from the place.</summary>
    /// <param name="seconds">The seconds, before the place when negative; a place before 0 or past the longest time is kept within them.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="seconds"/> is not a number or is infinite.</exception>
    public void Step(double seconds)
    {
        if (!double.IsFinite(seconds))
        {
            throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "The seconds must be a finite number.");
        }

        SeekTo(TimeSpan.FromSeconds(Math.Clamp(Position.TotalSeconds + seconds, 0, LongestPlaceSeconds)), true);
    }

    /// <summary>Seeks as the user would, to a place.</summary>
    /// <param name="position">The place.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SeekByUser(TimeSpan position) => SeekTo(position, true);

    /// <summary>Changes the volume as the user would, by a step.</summary>
    /// <param name="steps">The number of steps, down when negative.</param>
    public void Louder(int steps)
    {
        Volume += steps * VolumeStep;
        Announce();
    }

    /// <summary>Mutes or unmutes as the user would.</summary>
    public void ToggleMute()
    {
        Muted = !Muted;
        Announce();
    }

    /// <summary>Completes the element's change signals once it is disposed.</summary>
    private void Release()
    {
        Close();
        _watches.Dispose();
        _bar.Dispose();
        _picture.Dispose();
        _playToggled.CompleteAndDispose();
        _positionChanged.CompleteAndDispose();
        _ended.CompleteAndDispose();
        _failed.CompleteAndDispose();
        _accelerationChanged.CompleteAndDispose();
    }

    /// <summary>Keeps a way to open the media and opens it now when the player is already in a window.</summary>
    /// <typeparam name="TMedia">The type of the path or stream the media comes from.</typeparam>
    /// <param name="media">The path or stream.</param>
    /// <param name="open">Opens the media.</param>
    private void Begin<TMedia>(TMedia media, Func<TMedia, MediaSettings, VideoPresentation, MediaClock, MediaStreams> open)
    {
        _opener = (settings, presentation, clock) => open(media, settings, presentation, clock);
        if (ElementChanges.Owner(this) is not null)
        {
            Open();
        }
    }

    /// <summary>Opens the media on a worker.</summary>
    private void Open()
    {
        var host = ElementChanges.Owner(this)!;
        var opener = _opener!;
        var gpu = host.Platform?.Backend.Kind is { } kind && kind != RenderBackendKind.Cpu;
        var settings = new MediaSettings(host.Media ?? new ManagedMediaPlatform(), Acceleration, gpu, true, Time);
        var presentation = new VideoPresentation(() => host.Platform?.RequestFrame());
        Video = presentation;
        var play = _playing || (AutoPlay && !host.Look.ReduceMotion);
        Playing(play, false);
        var clock = new MediaClock(Time);
        var mailbox = new MediaMailbox(Marshal ?? SynchronizationContext.Current, Apply);
        _mailbox = mailbox;
        mailbox.Waiting(true);
        IsBuffering = true;
        ShowState();
        _session = new(() => opener(settings, presentation, clock), new(_startAt, play, !play), clock, _controls, mailbox);
        ShowGain();
        _controls.SetLoop(Loop);
    }

    /// <summary>Stops the media and lets go of it.</summary>
    private void Close()
    {
        _mailbox?.Detach();
        _mailbox = null;
        Closing = _session?.Completion ?? Closing;
        _session?.Dispose();
        _session = null;
        _opener = null;
        _stream?.Dispose();
        _stream = null;
        _startAt = 0;
        Video?.Dispose();
        Video = null;
        VideoSize = default;
        Duration = TimeSpan.Zero;
        ShowPosition(TimeSpan.Zero);
        IsBuffering = false;
        Error = string.Empty;
        _atEnd = false;
        _ = SetValue(ref _playing, false, nameof(IsPlaying));
        _bar.IsPlaying = false;
        ShowState();
        Invalidate(true);
    }

    /// <summary>Plays or pauses.</summary>
    /// <param name="play">Whether to play.</param>
    /// <param name="user">Whether the user asked, which is signalled.</param>
    private void Playing(bool play, bool user)
    {
        if (play && _atEnd)
        {
            _atEnd = false;
            _startAt = 0;
            ShowPosition(TimeSpan.Zero);
            _session!.Seek(0, true);
        }
        else if (_playing != play)
        {
            if (play)
            {
                _session?.Play();
            }
            else
            {
                _session?.Pause();
            }
        }

        if (_playing != play)
        {
            _ = SetValue(ref _playing, play, nameof(IsPlaying));
            _bar.IsPlaying = play;
            ShowState();
        }

        if (user)
        {
            _playToggled.OnNext(play);
        }
    }

    /// <summary>Goes to a place.</summary>
    /// <param name="position">The place.</param>
    /// <param name="user">Whether the user asked, which is signalled.</param>
    private void SeekTo(TimeSpan position, bool user)
    {
        var place = position < TimeSpan.Zero ? TimeSpan.Zero : position;
        if (_bar.CanSeek && place > _bar.Duration)
        {
            place = _bar.Duration;
        }

        ShowPosition(place);
        _startAt = place.TotalSeconds;
        _atEnd = false;
        if (_session is not null)
        {
            _session.Seek(_startAt, _playing);
            _mailbox!.Waiting(true);
            IsBuffering = true;
        }

        ShowState();
        if (user)
        {
            _positionChanged.OnNext(place);
        }
    }

    /// <summary>Gives the picture area its content and follows the bar, which read and move this player.</summary>
    private void Attach()
    {
        _picture.Content = new MediaPictureContent(this);
        _watches.Add(_bar.IsPlayingChanged.SubscribeSafe(UserToggled));
        _watches.Add(_bar.PositionChanged.SubscribeSafe(SeekByUser));
    }

    /// <summary>Follows a press of the bar's button.</summary>
    /// <param name="play">Whether the bar asks to play.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void UserToggled(bool play) => Playing(play, true);

    /// <summary>Passes the volume and the mute to the worker.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void ShowGain() => _controls.SetGain(Muted ? 0F : (float)_volume);

    /// <summary>Puts the bar at a position, and reports it when it moved.</summary>
    /// <param name="position">The position.</param>
    private void ShowPosition(TimeSpan position)
    {
        var before = _bar.Position;
        _bar.Position = position;
        if (_bar.Position != before)
        {
            ElementState.RaisePropertyChanged(this, nameof(Position));
        }
    }

    /// <summary>Works out the words of the state and marks the change for a screen reader.</summary>
    private void ShowState()
    {
        Announcement = new();
        if (IsBuffering)
        {
            _stateWords = BufferingText;
            return;
        }

        if (_playing)
        {
            _stateWords = PlayingText;
            return;
        }

        _stateWords = _atEnd ? EndedText : PausedText;
    }

    /// <summary>Marks a change a screen reader should speak.</summary>
    private void Announce() => Announcement = new();

    /// <summary>Takes what the worker found, on the player's own thread.</summary>
    /// <param name="events">What happened.</param>
    private void Apply(MediaEvents events)
    {
        if ((events & MediaEvents.Opened) != 0)
        {
            Opened(_mailbox!.Info!);
        }

        if ((events & MediaEvents.Resized) != 0)
        {
            VideoSize = Video!.Size;
            Invalidate(true);
        }

        if ((events & MediaEvents.Position) != 0)
        {
            ShowPosition(_mailbox!.Position);
        }

        if ((events & MediaEvents.Buffering) != 0)
        {
            IsBuffering = _mailbox!.IsBuffering;
            ShowState();
        }

        if ((events & MediaEvents.Ended) != 0)
        {
            Finished();
        }

        if ((events & MediaEvents.Failed) != 0)
        {
            Broke(_mailbox!.Error);
        }
    }

    /// <summary>Takes the details of the media that was opened.</summary>
    /// <param name="info">What opening found.</param>
    private void Opened(MediaInfo info)
    {
        Duration = info.Duration;
        AccelerationReason = info.Reason;
        if (ActiveAcceleration == info.Mode)
        {
            return;
        }

        ActiveAcceleration = info.Mode;
        _accelerationChanged.OnNext(info.Mode);
    }

    /// <summary>Marks the media as ended.</summary>
    private void Finished()
    {
        ShowPosition(_bar.Duration);
        _atEnd = true;
        _ = SetValue(ref _playing, false, nameof(IsPlaying));
        _bar.IsPlaying = false;
        ShowState();
        _ended.OnNext(RxVoid.Default);
    }

    /// <summary>Records and signals a failure.</summary>
    /// <param name="error">What went wrong.</param>
    private void Broke(string error)
    {
        Error = error;
        _ = SetValue(ref _playing, false, nameof(IsPlaying));
        _bar.IsPlaying = false;
        IsBuffering = false;
        ShowState();
        _failed.OnNext(error);
    }
}
