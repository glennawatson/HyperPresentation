// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using ReactiveUI.Primitives.Concurrency;

namespace HyperPresentation.Controls.Elements;

/// <summary>Plays a media file's pictures into a <see cref="VideoPresentation"/>, which an <see cref="ImageView"/> shows.</summary>
public static class VideoPlayback
{
    /// <summary>Plays the first video track in presentation order, silently, with the decoders HyperCodecs has built in.</summary>
    /// <param name="path">The media file.</param>
    /// <param name="presentation">The destination for completed pictures.</param>
    /// <param name="cancellationToken">Cancels between packets and pictures and while waiting to present.</param>
    /// <returns>A task that completes at the end of the video.</returns>
    /// <exception cref="NotSupportedException">HyperCodecs does not support the container or any of its video tracks.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Task PlayAsync(string path, VideoPresentation presentation, CancellationToken cancellationToken) =>
        PlayAsync(path, presentation, new(new ManagedMediaPlatform(), Acceleration.Auto, false, false, TimeProvider.System), cancellationToken);

    /// <summary>Plays a media file from its start to its end.</summary>
    /// <param name="path">The media file.</param>
    /// <param name="presentation">The destination for completed pictures.</param>
    /// <param name="settings">How the playback is set up.</param>
    /// <param name="cancellationToken">Cancels between packets and pictures and while waiting to present.</param>
    /// <returns>A task that completes at the end of the media.</returns>
    /// <exception cref="NotSupportedException">HyperCodecs does not support the container or any of its tracks.</exception>
    public static async Task PlayAsync(string path, VideoPresentation presentation, MediaSettings settings, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var streams = MediaStreams.Open(path, settings, presentation, new(settings.Time));
        var mailbox = new MediaMailbox(ImmediateSequencer.Instance, static _ => { });
        _ = await MediaSegments.RunAsync(streams, new(0, true, false), new(), mailbox, cancellationToken).ConfigureAwait(false);
    }
}
