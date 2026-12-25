// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperCodecs;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Platform.Browser;

/// <summary>
/// Decodes video with the browser's own decoder, which uses the machine's hardware where it can. The browser decodes on its own
/// time, so pictures arrive after their packets, and it hands each picture over as pixels ready to show. When the browser says
/// it cannot decode the video, the managed decoder decodes it from the first packet.
/// </summary>
/// <remarks>
/// It derives from <see cref="VideoDecoder"/> because HyperCodecs makes that class, and not an interface, what a player decodes
/// with. A picture's own planes are left empty: the picture's pixels stay in the page until the player copies them.
/// </remarks>
[DebuggerDisplay("BrowserVideoDecoder: by browser {IsDecodedByBrowser}, holding {_frames.Count}")]
public sealed class BrowserVideoDecoder : VideoDecoder, IDeferredVideoDecoder
{
    /// <summary>The most packets the browser is given before their pictures arrive, which bounds the pictures the page holds.</summary>
    private const int MostOnTheWay = 4;

    /// <summary>The browser's decoder.</summary>
    private readonly IPageVideo _page;

    /// <summary>Makes the managed decoder, for a video the browser cannot decode.</summary>
    private readonly Func<VideoDecoder?> _makeManaged;

    /// <summary>The pictures given to the player whose pixels the page still holds.</summary>
    private readonly List<VideoFrame> _frames = [];

    /// <summary>The page's id of each picture in <see cref="_frames"/>.</summary>
    private readonly List<int> _ids = [];

    /// <summary>The managed decoder, once the browser has said it cannot decode the video.</summary>
    private VideoDecoder? _managed;

    /// <summary>Whether the browser was asked if it can decode the video.</summary>
    private bool _asked;

    /// <summary>Initializes a new instance of the <see cref="BrowserVideoDecoder"/> class.</summary>
    /// <param name="page">The browser's decoder for the video, which this decoder lets go of.</param>
    /// <param name="width">The width of the pictures.</param>
    /// <param name="height">The height of the pictures.</param>
    /// <param name="makeManaged">Makes the managed decoder for the video, or gives <see langword="null"/> when there is none.</param>
    public BrowserVideoDecoder(IPageVideo page, int width, int height, Func<VideoDecoder?> makeManaged)
        : base(width, height)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(makeManaged);
        _page = page;
        _makeManaged = makeManaged;
    }

    /// <summary>Gets a value indicating whether the browser decodes the video. It is <see langword="false"/> until the first wait has asked.</summary>
    public bool IsDecodedByBrowser { get; private set; }

    /// <inheritdoc/>
    /// <exception cref="InvalidDataException">Neither the browser nor a managed decoder can decode the video.</exception>
    public async ValueTask WaitUntilReadyAsync(CancellationToken cancellationToken)
    {
        if (!_asked)
        {
            _asked = true;

            // The page's promises resolve on the page's thread, which is the one the decoder is used on.
            IsDecodedByBrowser = await _page.SupportedAsync().WaitAsync(cancellationToken).ConfigureAwait(true);
            if (!IsDecodedByBrowser)
            {
                _managed = _makeManaged() ?? throw new InvalidDataException("Neither the browser nor a managed decoder can decode this video.");
            }
        }

        while (IsDecodedByBrowser && _page.OnTheWay >= MostOnTheWay && _page.Failure.Length == 0)
        {
            await _page.WaitForPictureAsync().WaitAsync(cancellationToken).ConfigureAwait(true);
        }
    }

    /// <inheritdoc/>
    public async ValueTask WaitUntilFinishedAsync(CancellationToken cancellationToken)
    {
        if (IsDecodedByBrowser)
        {
            await _page.FinishAsync().WaitAsync(cancellationToken).ConfigureAwait(true);
        }
    }

    /// <inheritdoc/>
    public bool TryCopyPicture(VideoFrame picture, Span<byte> pixels)
    {
        var at = _frames.IndexOf(picture);
        if (at < 0)
        {
            return false;
        }

        _page.Copy(_ids[at], pixels);
        Forget(at);
        return true;
    }

    /// <inheritdoc/>
    /// <exception cref="InvalidOperationException">The decoder was given a packet before it was waited on.</exception>
    /// <exception cref="InvalidDataException">The browser's decoder failed.</exception>
    public override void Decode(MediaPacket packet, List<VideoFrame> output)
    {
        ArgumentNullException.ThrowIfNull(packet);
        ArgumentNullException.ThrowIfNull(output);
        if (_managed is { } managed)
        {
            managed.Decode(packet, output);
            return;
        }

        if (!IsDecodedByBrowser)
        {
            throw new InvalidOperationException("The decoder is waited on before it is given a packet, so it knows who decodes the video.");
        }

        ThrowIfFailed();
        _page.Decode(packet.Data, packet.Time, packet.IsKey);
        Take(output);
    }

    /// <inheritdoc/>
    /// <exception cref="InvalidDataException">The browser's decoder failed.</exception>
    public override void Flush(List<VideoFrame> output)
    {
        ArgumentNullException.ThrowIfNull(output);
        if (_managed is { } managed)
        {
            managed.Flush(output);
            return;
        }

        ThrowIfFailed();
        Take(output);
    }

    /// <inheritdoc/>
    public override void Reset()
    {
        _managed?.Reset();
        if (!IsDecodedByBrowser)
        {
            return;
        }

        _frames.Clear();
        _ids.Clear();
        _page.Reset();
    }

    /// <inheritdoc/>
    public override void Recycle(VideoFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        if (_managed is { } managed)
        {
            managed.Recycle(frame);
            return;
        }

        // A picture the player did not show was never copied, so the page still holds its pixels.
        var at = _frames.IndexOf(frame);
        if (at >= 0)
        {
            _page.Drop(_ids[at]);
            Forget(at);
        }

        base.Recycle(frame);
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        // Nothing here is left to a finalizer, so there is only the one way in.
        _frames.Clear();
        _ids.Clear();
        _page.Dispose();
        _managed?.Dispose();
    }

    /// <summary>Gives the player each picture that has arrived, in the order they arrived.</summary>
    /// <param name="output">Receives the pictures.</param>
    private void Take(List<VideoFrame> output)
    {
        while (_page.TryNext(out var picture))
        {
            var frame = RentFrame(picture.Width, picture.Height, picture.Time);
            _frames.Add(frame);
            _ids.Add(picture.Id);
            output.Add(frame);
        }
    }

    /// <summary>Stops holding a picture.</summary>
    /// <param name="at">The picture's place among those held.</param>
    private void Forget(int at)
    {
        _frames.RemoveAt(at);
        _ids.RemoveAt(at);
    }

    /// <summary>Throws when the browser's decoder has failed, with the browser's reason.</summary>
    /// <exception cref="InvalidDataException">The browser's decoder failed.</exception>
    private void ThrowIfFailed()
    {
        var failure = _page.Failure;
        if (failure.Length > 0)
        {
            throw new InvalidDataException($"The browser's video decoder failed: {failure}");
        }
    }
}
