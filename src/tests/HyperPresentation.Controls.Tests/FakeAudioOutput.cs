// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>A sound output that keeps what it is given and holds a write back while it has a tenth of a second of sound waiting, as a real device does.</summary>
[DebuggerDisplay("FakeAudioOutput: {Samples} samples")]
internal sealed class FakeAudioOutput : IAudioOutput
{
    /// <summary>The seconds of sound the device holds before a write waits.</summary>
    private const double Capacity = 0.1;

    /// <summary>Measures the time the sound has been playing.</summary>
    private readonly Stopwatch _clock = new();

    /// <summary>Keeps a write waiting for room.</summary>
    private readonly ManualResetEventSlim _room = new(false);

    /// <summary>The seconds of sound accepted since the stream started.</summary>
    private double _accepted;

    /// <summary>The samples a second for each channel.</summary>
    private int _rate = 1;

    /// <summary>The number of channels.</summary>
    private int _channels = 1;

    /// <inheritdoc/>
    public bool IsAvailable { get; set; } = true;

    /// <inheritdoc/>
    public TimeSpan Latency => TimeSpan.FromSeconds(Math.Max(0, _accepted - _clock.Elapsed.TotalSeconds));

    /// <summary>Gets the number of samples accepted, counting every channel.</summary>
    internal long Samples { get; private set; }

    /// <summary>Gets the number of times the player waited for room before a write.</summary>
    internal int RoomWaits { get; private set; }

    /// <summary>Gets the number of writes, accepted or not.</summary>
    internal int Writes { get; private set; }

    /// <summary>Gets the number of times the sound was thrown away.</summary>
    internal int Flushes { get; private set; }

    /// <summary>Gets a value indicating whether the stream was closed.</summary>
    internal bool IsClosed { get; private set; }

    /// <summary>Gets or sets a value indicating whether the stream opens.</summary>
    internal bool StartsOk { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether writes are accepted.</summary>
    internal bool AcceptsOk { get; set; } = true;

    /// <inheritdoc/>
    public bool Start(int sampleRate, int channels)
    {
        _rate = sampleRate;
        _channels = channels;
        _clock.Restart();
        return StartsOk;
    }

    /// <summary>Counts the wait and has room at once: this output's write waits by itself.</summary>
    /// <param name="cancellationToken">Not used, as nothing waits.</param>
    /// <returns>A completed task.</returns>
    public ValueTask WaitForRoomAsync(CancellationToken cancellationToken)
    {
        RoomWaits++;
        return ValueTask.CompletedTask;
    }

    /// <inheritdoc/>
    public bool Write(ReadOnlySpan<float> samples, CancellationToken cancellationToken)
    {
        Writes++;
        while (_accepted - _clock.Elapsed.TotalSeconds > Capacity)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                return false;
            }

            // The event is never set: waiting on it is a short, plain delay for a device that has no room yet.
            _ = _room.Wait(1, cancellationToken);
        }

        Samples += samples.Length;
        _accepted += (double)samples.Length / _channels / _rate;
        return AcceptsOk;
    }

    /// <inheritdoc/>
    public void Flush()
    {
        Flushes++;
        _accepted = _clock.Elapsed.TotalSeconds;
    }

    /// <inheritdoc/>
    public void Close() => IsClosed = true;

    /// <inheritdoc/>
    public void Dispose() => _room.Dispose();
}
