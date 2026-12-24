// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperCodecs;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Platform.Browser;

/// <summary>
/// What a browser gives a media player: the browser's own video decoder for the codecs every current browser decodes, the
/// managed decoders of HyperCodecs for the rest, and the page's sound.
/// </summary>
/// <param name="openSound">Opens a stream of the page's sound.</param>
/// <param name="openVideo">Opens the browser's decoder for a video, or gives <see langword="null"/> in a browser that has none.</param>
/// <param name="time">The clock a sound output's waits for room run on.</param>
[DebuggerDisplay("BrowserMediaPlatform")]
public sealed class BrowserMediaPlatform(Func<IPageSound> openSound, Func<BrowserVideoSettings, IPageVideo?> openVideo, TimeProvider time) : IMediaPlatform
{
    /// <summary>The managed decoders.</summary>
    private readonly ManagedMediaPlatform _managed = new();

    /// <inheritdoc/>
    public VideoDecoder? CreateDecoder(MediaTrack track, out bool isHardware)
    {
        ArgumentNullException.ThrowIfNull(track);
        if (OpenBrowserDecoder(track) is { } browser)
        {
            // The browser picks hardware where the machine has it, and does not say which it picked.
            isHardware = true;
            return browser;
        }

        return _managed.CreateDecoder(track, out isHardware);
    }

    /// <inheritdoc/>
    public VideoDecoder? CreateHardwareDecoder(MediaTrack track, out string? reason)
    {
        ArgumentNullException.ThrowIfNull(track);
        var browser = OpenBrowserDecoder(track);
        reason = browser is null ? "This browser has no video decoder for the video's codec that a page can give packets to." : null;
        return browser;
    }

    /// <inheritdoc/>
    public IAudioOutput? CreateAudioOutput()
    {
        var sound = openSound();
        if (sound.IsAvailable)
        {
            return new BrowserAudioOutput(sound, time);
        }

        sound.Dispose();
        return null;
    }

    /// <summary>Makes a decoder over the browser's own, for a track of a codec a browser is asked for.</summary>
    /// <param name="track">The video track.</param>
    /// <returns>The decoder, or <see langword="null"/> when the browser has none for the track.</returns>
    /// <remarks>The browser says whether it can decode the video only later, so the decoder is given the way to the managed one.</remarks>
    private BrowserVideoDecoder? OpenBrowserDecoder(MediaTrack track) =>
        BrowserVideoCodecs.SettingsOf(track) is { } settings && openVideo(settings) is { } page
            ? new(page, track.Width, track.Height, () => _managed.CreateDecoder(track, out _))
            : null;
}
