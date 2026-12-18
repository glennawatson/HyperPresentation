// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperCodecs;
using HyperCodecs.Platform.Audio;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Platform.Media;

/// <summary>
/// What a media player gets from an operating system's own decoders and sound output. The system's code is not named here: a platform project
/// gives the two factories it has, <c>PlatformVideoDecoders.Create</c> and <c>PlatformAudioOutputs.Create</c> of <c>HyperCodecs.Platform.Mac</c> on macOS
/// or of <c>HyperCodecs.Platform.Windows</c> for a Windows target, so this project holds no check for the system it runs on. With no factories it gives
/// the managed decoders and no sound. Linux has its own in <c>HyperPresentation.Platform.Linux</c>.
/// </summary>
[DebuggerDisplay("SystemMediaPlatform")]
public sealed class SystemMediaPlatform : IMediaPlatform
{
    /// <summary>Makes the system's decoder for a track, or the managed one when the system has none.</summary>
    private readonly Func<MediaTrack, VideoDecoder?> _decoders;

    /// <summary>Makes the system's sound output, or gives none.</summary>
    private readonly Func<IStreamingAudioOutput?> _outputs;

    /// <summary>Initializes a new instance of the <see cref="SystemMediaPlatform"/> class that gives the managed decoders and no sound.</summary>
    public SystemMediaPlatform()
        : this(VideoDecoders.Create, static () => null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SystemMediaPlatform"/> class over a system's decoders and sound output.</summary>
    /// <param name="decoders">Makes the decoder for a track: the system's when it has one, else the managed one.</param>
    /// <param name="outputs">Makes the system's sound output, or gives <see langword="null"/> when it has none.</param>
    public SystemMediaPlatform(Func<MediaTrack, VideoDecoder?> decoders, Func<IStreamingAudioOutput?> outputs)
    {
        ArgumentNullException.ThrowIfNull(decoders);
        ArgumentNullException.ThrowIfNull(outputs);
        _decoders = decoders;
        _outputs = outputs;
    }

    /// <summary>
    /// Finds whether a decoder is one the system gives, which any decoder that does not come from the HyperCodecs.Managed assembly is.
    /// The HyperCodecs assembly holds no decoders, only their base type.
    /// </summary>
    /// <param name="decoder">The decoder.</param>
    /// <returns><see langword="true"/> when the system's hardware makes the pictures.</returns>
    public static bool IsSystemDecoder(VideoDecoder decoder)
    {
        ArgumentNullException.ThrowIfNull(decoder);
        return decoder.GetType().Assembly != typeof(VideoDecoders).Assembly;
    }

    /// <summary>Keeps a decoder only when the system's hardware makes the pictures, and disposes one that is the managed fallback.</summary>
    /// <param name="decoder">The decoder the system's own choice gave, or <see langword="null"/> for none.</param>
    /// <param name="reason">Receives why there is no hardware decoder, or <see langword="null"/> when there is one.</param>
    /// <returns>The hardware decoder, or <see langword="null"/>.</returns>
    public static VideoDecoder? OnlyHardware(VideoDecoder? decoder, out string? reason)
    {
        if (decoder is not null && IsSystemDecoder(decoder))
        {
            reason = null;
            return decoder;
        }

        decoder?.Dispose();
        reason = "The system gives no hardware decoder for this video.";
        return null;
    }

    /// <summary>Gives the sound output of a system's streaming output.</summary>
    /// <param name="output">The system's output, or <see langword="null"/> when it has none.</param>
    /// <returns>The sound output, or <see langword="null"/> when the system has none.</returns>
    public static IAudioOutput? AudioOutputOf(IStreamingAudioOutput? output) => output is null ? null : new SystemAudioOutput(output);

    /// <inheritdoc/>
    public VideoDecoder? CreateDecoder(MediaTrack track, out bool isHardware)
    {
        var decoder = _decoders(track);
        isHardware = decoder is not null && IsSystemDecoder(decoder);
        return decoder;
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public VideoDecoder? CreateHardwareDecoder(MediaTrack track, out string? reason) =>
        OnlyHardware(_decoders(track), out reason);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IAudioOutput? CreateAudioOutput() => AudioOutputOf(_outputs());
}
