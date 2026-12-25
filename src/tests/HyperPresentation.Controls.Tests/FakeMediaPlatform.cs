// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperCodecs;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>A media platform the test sets up: whether it has a hardware decoder (the managed one, called hardware) and what sound output it gives.</summary>
/// <param name="hardware">Whether the platform has a hardware decoder.</param>
/// <param name="audio">The sound output it gives, or <see langword="null"/> for none.</param>
[DebuggerDisplay("FakeMediaPlatform: hardware made {HardwareMade}")]
internal sealed class FakeMediaPlatform(bool hardware, FakeAudioOutput? audio) : IMediaPlatform
{
    /// <summary>Gets a value indicating whether a refused hardware decoder gives no reason.</summary>
    internal bool IsSilent { get; init; }

    /// <summary>Gets a value indicating whether the decoders give two pictures for each packet.</summary>
    internal bool Bursts { get; init; }

    /// <summary>Gets a value indicating whether the decoders are ones the player waits on, as it waits on one whose pictures arrive later.</summary>
    internal bool Defers { get; init; }

    /// <summary>Gets a value indicating whether a decoder the player waits on hands its pictures over as ready pixels.</summary>
    internal bool GivesPixels { get; init; }

    /// <summary>Gets the last decoder made that the player waits on.</summary>
    internal FakeDeferredVideoDecoder? Deferred { get; private set; }

    /// <summary>Gets how many hardware decoders were made.</summary>
    internal int HardwareMade { get; private set; }

    /// <summary>Gets how many decoders the system's own choice made.</summary>
    internal int DefaultMade { get; private set; }

    /// <inheritdoc/>
    public VideoDecoder? CreateDecoder(MediaTrack track, out bool isHardware)
    {
        DefaultMade++;
        isHardware = hardware;
        return Made(track);
    }

    /// <inheritdoc/>
    public VideoDecoder? CreateHardwareDecoder(MediaTrack track, out string? reason)
    {
        HardwareMade++;
        reason = hardware || IsSilent ? null : "There is no hardware here.";
        return hardware ? Made(track) : null;
    }

    /// <inheritdoc/>
    public IAudioOutput? CreateAudioOutput() => audio;

    /// <summary>Makes the decoder of a track, wrapped to give two pictures a packet when asked.</summary>
    /// <param name="track">The track.</param>
    /// <returns>The decoder, or <see langword="null"/> when none reads the track.</returns>
    private VideoDecoder? Made(MediaTrack track)
    {
        var decoder = VideoDecoders.Create(track);
        if (decoder is not null && Defers)
        {
            Deferred = new(decoder, GivesPixels);
            return Deferred;
        }

        return decoder is not null && Bursts ? new FakeBurstVideoDecoder(decoder) : decoder;
    }
}
