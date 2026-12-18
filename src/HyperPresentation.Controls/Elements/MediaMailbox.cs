// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Carries what the playback worker finds to the thread that owns the player. The worker leaves the latest values here and sets a flag; at
/// most one post to the owner's context is waiting at a time, so a video that moves the place many times a second queues nothing more
/// than a single call, and the call allocates nothing. With no context the owner is told on the worker's own thread.
/// </summary>
[DebuggerDisplay("MediaMailbox: {Position} ticks, buffering {IsBuffering}")]
public sealed class MediaMailbox
{
    /// <summary>How far the place moves before the owner is told, in ticks: a tenth of a second.</summary>
    private const long PositionStep = TimeSpan.TicksPerSecond / 10;

    /// <summary>The context of the owner's thread, or <see langword="null"/> to tell the owner on the worker's thread.</summary>
    private readonly SynchronizationContext? _context;

    /// <summary>What the owner does with the events.</summary>
    private readonly Action<MediaEvents> _apply;

    /// <summary>The call that tells the owner, made once and posted each time.</summary>
    private readonly SendOrPostCallback _tell;

    /// <summary>The events not yet told, as <see cref="MediaEvents"/> bits.</summary>
    private int _events;

    /// <summary>Whether a call to the owner is waiting, as 0 or 1.</summary>
    private int _posted;

    /// <summary>Whether the owner has moved on and wants to hear nothing more, as 0 or 1.</summary>
    private int _detached;

    /// <summary>The latest place in the media, in ticks.</summary>
    private long _position;

    /// <summary>The place the owner was last told, in ticks.</summary>
    private long _told;

    /// <summary>Whether the player waits for pictures, as 0 or 1.</summary>
    private int _buffering;

    /// <summary>The details of the opened media.</summary>
    private MediaInfo? _info;

    /// <summary>What went wrong.</summary>
    private string _error = string.Empty;

    /// <summary>Initializes a new instance of the <see cref="MediaMailbox"/> class.</summary>
    /// <param name="context">The context of the owner's thread, or <see langword="null"/> to tell the owner on the worker's thread.</param>
    /// <param name="apply">What the owner does with the events, on its own thread.</param>
    public MediaMailbox(SynchronizationContext? context, Action<MediaEvents> apply)
    {
        _context = context;
        _apply = apply;
        _tell = Tell;
    }

    /// <summary>Gets the latest place in the media.</summary>
    public TimeSpan Position => TimeSpan.FromTicks(Volatile.Read(ref _position));

    /// <summary>Gets a value indicating whether the player waits for pictures.</summary>
    public bool IsBuffering => Volatile.Read(ref _buffering) != 0;

    /// <summary>Gets the details of the opened media, or <see langword="null"/> before it is opened.</summary>
    public MediaInfo? Info => Volatile.Read(ref _info);

    /// <summary>Gets what went wrong, or empty.</summary>
    public string Error => Volatile.Read(ref _error);

    /// <summary>Says the media is open.</summary>
    /// <param name="info">What opening found.</param>
    public void Opened(MediaInfo info)
    {
        Volatile.Write(ref _info, info);
        Raise(MediaEvents.Opened);
    }

    /// <summary>Records the place in the media, and tells the owner when it has moved a tenth of a second since it was last told.</summary>
    /// <param name="seconds">The place in seconds.</param>
    public void Moved(double seconds)
    {
        var ticks = (long)(seconds * TimeSpan.TicksPerSecond);
        Volatile.Write(ref _position, ticks);
        if (Math.Abs(ticks - Volatile.Read(ref _told)) < PositionStep)
        {
            return;
        }

        Volatile.Write(ref _told, ticks);
        Raise(MediaEvents.Position);
    }

    /// <summary>Says the player started or stopped waiting for pictures, telling the owner only when that changed.</summary>
    /// <param name="waiting">Whether it waits.</param>
    public void Waiting(bool waiting)
    {
        if (Interlocked.Exchange(ref _buffering, waiting ? 1 : 0) != (waiting ? 1 : 0))
        {
            Raise(MediaEvents.Buffering);
        }
    }

    /// <summary>Says the media played to its end.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Ended() => Raise(MediaEvents.Ended);

    /// <summary>Says playing failed.</summary>
    /// <param name="error">What went wrong, in plain words.</param>
    public void Failed(string error)
    {
        Volatile.Write(ref _error, error);
        Raise(MediaEvents.Failed);
    }

    /// <summary>Says the size of the pictures changed.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Resized() => Raise(MediaEvents.Resized);

    /// <summary>Stops telling the owner anything, as when the owner moves on to other media.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Detach() => Volatile.Write(ref _detached, 1);

    /// <summary>Sets an event and arranges for the owner to be told.</summary>
    /// <param name="raised">The event.</param>
    private void Raise(MediaEvents raised)
    {
        if (Volatile.Read(ref _detached) != 0)
        {
            return;
        }

        _ = Interlocked.Or(ref _events, (int)raised);
        if (Interlocked.Exchange(ref _posted, 1) != 0)
        {
            return;
        }

        if (_context is null)
        {
            Tell(null);
            return;
        }

        _context.Post(_tell, null);
    }

    /// <summary>Tells the owner what happened since it was last told.</summary>
    /// <param name="state">Not used.</param>
    private void Tell(object? state)
    {
        Volatile.Write(ref _posted, 0);
        var raised = (MediaEvents)Interlocked.Exchange(ref _events, 0);

        // A telling can find nothing when an earlier one took what was raised just after the flag was cleared; the owner takes that as nothing to do.
        if (Volatile.Read(ref _detached) == 0)
        {
            _apply(raised);
        }
    }
}
