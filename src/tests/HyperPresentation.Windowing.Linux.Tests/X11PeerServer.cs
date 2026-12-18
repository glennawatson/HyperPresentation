// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Tests;

/// <summary>Keeps a peer answering requests for its selection while a window asks for the text synchronously.</summary>
internal static class X11PeerServer
{
    /// <summary>How often the loop looks for a request, in milliseconds.</summary>
    private const int ServeMilliseconds = 2;

    /// <summary>Answers requests for a selection the peer owns until the token is cancelled.</summary>
    /// <param name="peer">The peer, which nothing else uses while this runs.</param>
    /// <param name="mode">How requests are answered.</param>
    /// <param name="text">The text given when the mode is <see cref="PeerSelectionMode.Text"/>.</param>
    /// <param name="token">Ends the serving.</param>
    /// <returns>A task that finishes after the token is cancelled.</returns>
    internal static async Task ServeAsync(X11Peer peer, PeerSelectionMode mode, string text, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(peer);
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(ServeMilliseconds));
        try
        {
            while (await timer.WaitForNextTickAsync(token).ConfigureAwait(false))
            {
                peer.AnswerPending(mode, text);
            }
        }
        catch (OperationCanceledException)
        {
            // Cancelling is how the caller says the paste is over.
        }
    }
}
