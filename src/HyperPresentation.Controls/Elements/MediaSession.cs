// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading.Channels;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// One media file being played for a <see cref="MediaPlayer"/>. A single worker opens the file and then plays it one stretch at a time:
/// each command (play, pause, seek) cancels the stretch that runs and the newest command starts the next, so the commands never queue up.
/// </summary>
[DebuggerDisplay("MediaSession: {Position} s")]
public sealed class MediaSession : IDisposable
{
    /// <summary>Makes cancelling the running stretch and replacing the waiting command one step.</summary>
    private readonly Lock _gate = new();

    /// <summary>The newest command waiting for the worker.</summary>
    private readonly Channel<MediaRequest> _requests = Channel.CreateBounded<MediaRequest>(
        new BoundedChannelOptions(1) { SingleReader = true, FullMode = BoundedChannelFullMode.DropOldest });

    /// <summary>The settings the user changes while the media plays.</summary>
    private readonly MediaControls _controls;

    /// <summary>Where the worker leaves what it finds.</summary>
    private readonly MediaMailbox _mailbox;

    /// <summary>Stops the worker, or <see langword="null"/> once the worker has stopped; the worker owns the source it cancels.</summary>
    private Action? _stopWorker;

    /// <summary>Stops the stretch that runs, or <see langword="null"/> when none does; the worker owns the source it cancels.</summary>
    private Action? _stopStretch;

    /// <summary>Initializes a new instance of the <see cref="MediaSession"/> class and starts its worker.</summary>
    /// <param name="open">Opens the media on the worker.</param>
    /// <param name="first">What to do once the media is open.</param>
    /// <param name="clock">The clock the playback follows.</param>
    /// <param name="controls">The settings the user changes while the media plays.</param>
    /// <param name="mailbox">Where the worker leaves what it finds.</param>
    public MediaSession(Func<MediaStreams> open, MediaRequest first, MediaClock clock, MediaControls controls, MediaMailbox mailbox)
    {
        Clock = clock;
        _controls = controls;
        _mailbox = mailbox;
        var stop = new CancellationTokenSource();
        _stopWorker = stop.Cancel;
        Completion = Task.Run(() => WorkAsync(open, first, stop), CancellationToken.None);
    }

    /// <summary>Gets the task that ends once the worker has stopped and let go of the media.</summary>
    public Task Completion { get; }

    /// <summary>Gets the clock the playback follows.</summary>
    public MediaClock Clock { get; }

    /// <summary>Gets the place in the media in seconds.</summary>
    public double Position => Clock.Position;

    /// <inheritdoc/>
    public void Dispose()
    {
        lock (_gate)
        {
            _ = _requests.Writer.TryComplete();
            _stopWorker?.Invoke();
        }
    }

    /// <summary>Starts playing from where the media is.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Play() => Request(new(Position, true, false));

    /// <summary>Stops where the media is.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Pause() => Request(new(Position, false, false));

    /// <summary>Goes to a place and shows its picture, or plays on from it.</summary>
    /// <param name="seconds">The place in seconds.</param>
    /// <param name="play">Whether to play on.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Seek(double seconds, bool play) => Request(new(seconds, play, !play));

    /// <summary>Says what follows a stretch. A loop never ends: a command given as a pass ran out is taken instead of the next pass.</summary>
    /// <param name="ranOut">Whether the stretch was playing and reached the end of the media.</param>
    /// <param name="loop">Whether the media is to loop.</param>
    /// <param name="commandWaiting">Whether the user has given a command not yet taken.</param>
    /// <returns>What to do.</returns>
    internal static StretchEnd After(bool ranOut, bool loop, bool commandWaiting)
    {
        if (!ranOut)
        {
            return StretchEnd.Wait;
        }

        if (!loop)
        {
            return StretchEnd.Ended;
        }

        return commandWaiting ? StretchEnd.Wait : StretchEnd.StartOver;
    }

    /// <summary>Gives the worker a command and stops the stretch that runs.</summary>
    /// <param name="request">The command.</param>
    private void Request(MediaRequest request)
    {
        lock (_gate)
        {
            _ = _requests.Writer.TryWrite(request);
            _stopStretch?.Invoke();
        }
    }

    /// <summary>Opens the media and plays it as commanded until the session is disposed.</summary>
    /// <param name="open">Opens the media.</param>
    /// <param name="first">What to do once the media is open.</param>
    /// <param name="stop">Stops the worker; the worker disposes it.</param>
    /// <returns>A task that completes when the worker has let go of the media.</returns>
    private async Task WorkAsync(Func<MediaStreams> open, MediaRequest first, CancellationTokenSource stop)
    {
        MediaStreams? streams = null;
        using var retire = new ScopeExit(() =>
        {
            streams?.Dispose();
            lock (_gate)
            {
                // A later Dispose must not cancel a source that is gone.
                _stopWorker = null;
                stop.Dispose();
            }
        });
        try
        {
            streams = open();
            _mailbox.Opened(streams.Info);
            await PlayAsync(streams, first, stop.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            // The session was disposed.
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            _mailbox.Failed(exception.Message);
        }
    }

    /// <summary>Runs one stretch after another, each from the newest command, until the session is disposed.</summary>
    /// <param name="streams">The open media.</param>
    /// <param name="first">The first command.</param>
    /// <param name="cancellationToken">Stops the worker.</param>
    /// <returns>A task that completes when the session is disposed.</returns>
    private async Task PlayAsync(MediaStreams streams, MediaRequest first, CancellationToken cancellationToken)
    {
        var request = first;
        while (true)
        {
            var ended = await RunStretchAsync(streams, request, cancellationToken).ConfigureAwait(false);
            var after = After(ended && request.Play, _controls.Loop, _requests.Reader.TryPeek(out _));
            if (after == StretchEnd.StartOver)
            {
                request = new(0, true, false);
                continue;
            }

            if (after == StretchEnd.Ended)
            {
                _mailbox.Ended();
            }

            // Disposing completes the channel, which ends this wait; the token is for the stretch, not for an idle worker.
            if (!await _requests.Reader.WaitToReadAsync(CancellationToken.None).ConfigureAwait(false))
            {
                return;
            }

            request = await _requests.Reader.ReadAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>Plays one stretch, which a new command ends early.</summary>
    /// <param name="streams">The open media.</param>
    /// <param name="request">The command.</param>
    /// <param name="cancellationToken">Stops the worker.</param>
    /// <returns><see langword="true"/> when the stretch reached the end of the media.</returns>
    private async Task<bool> RunStretchAsync(MediaStreams streams, MediaRequest request, CancellationToken cancellationToken)
    {
        using var stretch = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        using var forget = new ScopeExit(() =>
        {
            lock (_gate)
            {
                _stopStretch = null;
            }
        });
        bool waiting;
        lock (_gate)
        {
            _stopStretch = stretch.Cancel;
            waiting = _requests.Reader.TryPeek(out _);
        }

        try
        {
            // A command that came while the last stretch ended is already waiting, so this stretch is over before it begins.
            if (waiting)
            {
                await stretch.CancelAsync().ConfigureAwait(false);
            }

            return await MediaSegments.RunAsync(streams, request, _controls, _mailbox, stretch.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return false;
        }
    }
}
