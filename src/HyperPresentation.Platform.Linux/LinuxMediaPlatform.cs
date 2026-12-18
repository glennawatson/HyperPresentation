// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperCodecs;
using HyperCodecs.Platform.Audio;
using HyperCodecs.Platform.Video;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Platform.Media;

namespace HyperPresentation.Platform.Linux;

/// <summary>What Linux gives a media player, through HyperCodecs: VA-API video decoding, and sound through PulseAudio or PipeWire.</summary>
[DebuggerDisplay("LinuxMediaPlatform")]
public sealed class LinuxMediaPlatform : IMediaPlatform
{
    /// <inheritdoc/>
    public VideoDecoder? CreateDecoder(MediaTrack track, out bool isHardware)
    {
        var decoder = PlatformVideoDecoders.Create(track);
        isHardware = decoder is not null && SystemMediaPlatform.IsSystemDecoder(decoder);
        return decoder;
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public VideoDecoder? CreateHardwareDecoder(MediaTrack track, out string? reason) => PlatformVideoDecoders.TryCreate(track, out reason);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IAudioOutput? CreateAudioOutput() => PlatformAudioOutputs.Create() is { } output ? new SystemAudioOutput(output) : null;
}
