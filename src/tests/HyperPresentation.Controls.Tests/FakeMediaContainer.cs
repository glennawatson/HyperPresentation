// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperCodecs;

namespace HyperPresentation.Controls.Tests;

/// <summary>A media file made of packets the test lists, which plays pictures and sound together. Derives from <see cref="MediaContainer"/>, which HyperCodecs asks each container to.</summary>
[DebuggerDisplay("FakeMediaContainer: {_packets.Count} packets")]
internal sealed class FakeMediaContainer : MediaContainer
{
    /// <summary>The seconds of sound in each packet of sound.</summary>
    internal const double SoundSeconds = 0.01;

    /// <summary>The samples a second of the sound.</summary>
    internal const int SoundRate = 48_000;

    /// <summary>The bytes of one sample frame of the sound: two channels of 16 bits.</summary>
    internal const int SoundFrameBytes = 4;

    /// <summary>How much lighter each picture is than the one before.</summary>
    private const int ShadeStep = 20;

    /// <summary>The packets in the order the file stores them.</summary>
    private readonly List<FakePacket> _packets;

    /// <summary>The tracks.</summary>
    private readonly MediaTrack[] _tracks;

    /// <summary>Completes when a read finds no packet left.</summary>
    private readonly TaskCompletionSource _drained = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>The next packet to read.</summary>
    private int _next;

    /// <summary>Initializes a new instance of the <see cref="FakeMediaContainer"/> class.</summary>
    /// <param name="tracks">The tracks.</param>
    /// <param name="packets">The packets.</param>
    /// <param name="duration">The length of the file.</param>
    internal FakeMediaContainer(MediaTrack[] tracks, List<FakePacket> packets, TimeSpan duration)
    {
        _tracks = tracks;
        _packets = packets;
        Duration = duration;
    }

    /// <inheritdoc/>
    public override IReadOnlyList<MediaTrack> Tracks => _tracks;

    /// <inheritdoc/>
    public override TimeSpan Duration { get; }

    /// <summary>Gets the number of packets read before reading fails.</summary>
    internal int FailAfter { get; init; } = int.MaxValue;

    /// <summary>Gets a value indicating whether a seek goes back to the start of the file, as a seek to the key picture before the place does.</summary>
    internal bool SeeksToStart { get; init; }

    /// <summary>Gets how many times the file was sought.</summary>
    internal int Seeks { get; private set; }

    /// <summary>Gets a value indicating whether the file was disposed.</summary>
    internal bool IsDisposed { get; private set; }

    /// <summary>Gets a task that completes when a read finds no packet left, after every picture before it was queued.</summary>
    internal Task Drained => _drained.Task;

    /// <inheritdoc/>
    public override bool ReadPacket(MediaPacket packet)
    {
        if (_next >= FailAfter)
        {
            throw new IOException("The file cannot be read.");
        }

        if (_next >= _packets.Count)
        {
            _ = _drained.TrySetResult();
            return false;
        }

        var read = _packets[_next];
        _next++;
        read.Data.CopyTo(packet.Begin(read.Track, read.Data.Length, read.Time, read.Duration, true));
        return true;
    }

    /// <inheritdoc/>
    public override bool Seek(TimeSpan position)
    {
        Seeks++;
        var found = SeeksToStart ? 0 : _packets.FindIndex(packet => packet.Time >= position.TotalSeconds);
        _next = found < 0 ? _packets.Count : found;
        return true;
    }

    /// <summary>Builds a file of flat grey pictures and, when asked, silent stereo sound that runs as long as the pictures.</summary>
    /// <param name="frames">The number of pictures.</param>
    /// <param name="frameSeconds">The time each picture is shown.</param>
    /// <param name="sound">Whether the file has sound.</param>
    /// <param name="cancellationToken">Cancels encoding.</param>
    /// <returns>The file.</returns>
    internal static FakeMediaContainer Build(int frames, double frameSeconds, bool sound, CancellationToken cancellationToken)
    {
        var tracks = sound ? new[] { MediaFiles.MotionJpegTrack(0), MediaFiles.AudioTrack(1) } : [MediaFiles.MotionJpegTrack(0)];
        var packets = new List<FakePacket>();
        for (var index = 0; index < frames; index++)
        {
            packets.Add(new(0, index * frameSeconds, frameSeconds, MediaFiles.Jpeg((byte)(index * ShadeStep), cancellationToken).ToArray()));
        }

        if (sound)
        {
            var bytes = new byte[(int)(SoundSeconds * SoundRate) * SoundFrameBytes];
            for (var at = 0.0; at < frames * frameSeconds; at += SoundSeconds)
            {
                packets.Add(new(1, at, SoundSeconds, bytes));
            }
        }

        packets.Sort(static (left, right) => left.Time.CompareTo(right.Time));
        return new(tracks, packets, TimeSpan.FromSeconds(frames * frameSeconds));
    }

    /// <summary>Makes a file of the same packets that cannot be read past a number of them.</summary>
    /// <param name="packets">The number of packets that can be read.</param>
    /// <returns>The new file.</returns>
    internal FakeMediaContainer Truncated(int packets) => new(_tracks, _packets, Duration) { FailAfter = packets };

    /// <summary>Counts the samples of sound in the file, every channel included.</summary>
    /// <returns>The number of samples.</returns>
    internal long CountSamples() => _packets.Where(static packet => packet.Track != 0).Sum(static packet => (long)packet.Data.Length / sizeof(short));

    /// <summary>Spoils the bytes of the first picture so a decoder refuses it.</summary>
    internal void Damage()
    {
        var first = _packets.First(static packet => packet.Track == 0);
        first.Data.AsSpan().Clear();
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing) => IsDisposed = true;
}
