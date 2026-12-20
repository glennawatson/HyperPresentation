// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Diagnostics;
using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives.Concurrency;

namespace HyperPresentation.Controls.Tests;

/// <summary>Everything one playback of a <see cref="FakeMediaContainer"/> needs, and what it reported.</summary>
[DebuggerDisplay("MediaRig: {Requests} frames requested")]
internal sealed class MediaRig : IDisposable
{
    /// <summary>The seconds the tests wait for something that should happen quickly before they fail.</summary>
    internal const double PatienceSeconds = 20;

    /// <summary>The count of pictures requested.</summary>
    private int _requests;

    /// <summary>Whether a session now owns the streams.</summary>
    private bool _handedOver;

    /// <summary>Initializes a new instance of the <see cref="MediaRig"/> class.</summary>
    /// <param name="container">The file.</param>
    /// <param name="platform">What the system gives.</param>
    /// <param name="acceleration">The acceleration asked for.</param>
    /// <param name="gpuWindow">Whether the window draws on the GPU.</param>
    /// <param name="time">Where the time comes from.</param>
    internal MediaRig(FakeMediaContainer container, IMediaPlatform platform, Acceleration acceleration, bool gpuWindow, TimeProvider time)
    {
        Container = container;
        Presentation = new(() => Interlocked.Increment(ref _requests));
        Clock = new(time);
        Mailbox = new(ImmediateSequencer.Instance, Told.Enqueue);
        Controls = new();
        Streams = MediaStreams.Open(container, new(platform, acceleration, gpuWindow, true, time), Presentation, Clock);
    }

    /// <summary>Gets the events the mailbox told, in order.</summary>
    internal ConcurrentQueue<MediaEvents> Told { get; } = [];

    /// <summary>Gets the pictures requested.</summary>
    internal int Requests => Volatile.Read(ref _requests);

    /// <summary>Gets the file.</summary>
    internal FakeMediaContainer Container { get; }

    /// <summary>Gets where the pictures go.</summary>
    internal VideoPresentation Presentation { get; }

    /// <summary>Gets the clock.</summary>
    internal MediaClock Clock { get; }

    /// <summary>Gets what the worker tells the owner.</summary>
    internal MediaMailbox Mailbox { get; }

    /// <summary>Gets the settings the user changes while the media plays.</summary>
    internal MediaControls Controls { get; }

    /// <summary>Gets the open media.</summary>
    internal MediaStreams Streams { get; }

    /// <summary>Gets everything the mailbox told, as one set of events.</summary>
    internal MediaEvents AllTold => Told.Aggregate(MediaEvents.None, static (all, one) => all | one);

    /// <inheritdoc/>
    public void Dispose()
    {
        if (!_handedOver)
        {
            Streams.Dispose();
        }

        Presentation.Dispose();
    }

    /// <summary>Gives the streams to a session, which disposes them when its worker ends; the rig then leaves them alone.</summary>
    /// <returns>The streams.</returns>
    internal MediaStreams HandToSession()
    {
        _handedOver = true;
        return Streams;
    }

    /// <summary>Finds whether the mailbox told of an event.</summary>
    /// <param name="events">The event.</param>
    /// <returns><see langword="true"/> when it did.</returns>
    internal bool Saw(MediaEvents events) => (AllTold & events) != 0;

    /// <summary>Counts how many times the mailbox told of an event.</summary>
    /// <param name="events">The event.</param>
    /// <returns>The count.</returns>
    internal int CountOf(MediaEvents events) => Told.Count(told => (told & events) != 0);

    /// <summary>Plays one stretch.</summary>
    /// <param name="request">Where to be and whether to play on.</param>
    /// <param name="cancellationToken">Stops the stretch.</param>
    /// <returns>Whether the stretch reached the end.</returns>
    internal Task<bool> RunAsync(MediaRequest request, CancellationToken cancellationToken) =>
        MediaSegments.RunAsync(Streams, request, Controls, Mailbox, cancellationToken);
}
