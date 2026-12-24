// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Platform.Browser;

/// <summary>
/// The browser's decoder for one video. <see cref="PageVideo"/> answers with a real page; a test gives a
/// <see cref="BrowserVideoDecoder"/> its own. Every call belongs to the page's thread.
/// </summary>
public interface IPageVideo : IDisposable
{
    /// <summary>Gets the number of packets given whose pictures have not arrived.</summary>
    int OnTheWay { get; }

    /// <summary>Gets why the decoder failed, or empty when it has not.</summary>
    string Failure { get; }

    /// <summary>Waits for the browser to say whether it can decode the video. No packet may be given before it says yes.</summary>
    /// <returns>A task that gives the answer.</returns>
    Task<bool> SupportedAsync();

    /// <summary>Gives the decoder a packet.</summary>
    /// <param name="data">The packet.</param>
    /// <param name="time">When its picture is shown, in seconds.</param>
    /// <param name="isKey">Whether the picture needs no other picture.</param>
    void Decode(ReadOnlySpan<byte> data, double time, bool isKey);

    /// <summary>Takes the next picture that arrived, the first to arrive first.</summary>
    /// <param name="picture">Receives the picture.</param>
    /// <returns><see langword="true"/> when there was one.</returns>
    bool TryNext(out BrowserPicture picture);

    /// <summary>Copies a picture's pixels as blue, green, red and alpha bytes, and lets the page forget them.</summary>
    /// <param name="id">The picture's id.</param>
    /// <param name="pixels">Receives the pixels: the picture's width times its height times four bytes.</param>
    void Copy(int id, Span<byte> pixels);

    /// <summary>Lets the page forget a picture that is not shown.</summary>
    /// <param name="id">The picture's id.</param>
    void Drop(int id);

    /// <summary>Waits until a picture has arrived, none is on its way, or the decoder has failed.</summary>
    /// <returns>A task that completes then.</returns>
    Task WaitForPictureAsync();

    /// <summary>Waits until every picture on its way has arrived.</summary>
    /// <returns>A task that completes then.</returns>
    Task FinishAsync();

    /// <summary>Makes the decoder forget what it was given and what arrived, for a move to another place in the video.</summary>
    void Reset();
}
