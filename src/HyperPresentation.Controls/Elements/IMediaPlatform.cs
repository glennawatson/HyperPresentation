// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperCodecs;

namespace HyperPresentation.Controls.Elements;

/// <summary>What the operating system gives a media player: hardware video decoders and a sound output. A platform package supplies one.</summary>
public interface IMediaPlatform
{
    /// <summary>Makes the decoder the system prefers for a track: hardware for large pictures where it has one, otherwise the managed decoder.</summary>
    /// <param name="track">The picture track.</param>
    /// <param name="isHardware">Receives whether the decoder is the system's hardware decoder.</param>
    /// <returns>The decoder, owned by the caller, or <see langword="null"/> when no decoder reads the track's coding.</returns>
    VideoDecoder? CreateDecoder(MediaTrack track, out bool isHardware);

    /// <summary>Makes the hardware decoder for a track, whatever the size of its pictures.</summary>
    /// <param name="track">The picture track.</param>
    /// <param name="reason">Receives why there is no hardware decoder, in plain words, when there is none.</param>
    /// <returns>The decoder, owned by the caller, or <see langword="null"/> when the system has none for the track.</returns>
    VideoDecoder? CreateHardwareDecoder(MediaTrack track, out string? reason);

    /// <summary>Makes a sound output.</summary>
    /// <returns>The output, owned by the caller, or <see langword="null"/> when the system has none.</returns>
    IAudioOutput? CreateAudioOutput();
}
