// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperCodecs;

namespace HyperPresentation.Controls.Elements;

/// <summary>The media platform of a host that was given none: the managed decoders of HyperCodecs, no hardware decoder and no sound.</summary>
[DebuggerDisplay("ManagedMediaPlatform")]
public sealed class ManagedMediaPlatform : IMediaPlatform
{
    /// <inheritdoc/>
    public VideoDecoder? CreateDecoder(MediaTrack track, out bool isHardware)
    {
        isHardware = false;
        return VideoDecoders.Create(track);
    }

    /// <inheritdoc/>
    public VideoDecoder? CreateHardwareDecoder(MediaTrack track, out string? reason)
    {
        ArgumentNullException.ThrowIfNull(track);
        reason = "This app has no hardware video decoder.";
        return null;
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IAudioOutput? CreateAudioOutput() => null;
}
