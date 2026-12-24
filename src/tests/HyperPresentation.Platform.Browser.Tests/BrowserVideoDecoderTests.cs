// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperCodecs;

namespace HyperPresentation.Platform.Browser.Tests;

/// <summary>Checks the decoder over a browser's own: pictures that arrive later, pixels the page hands over, and the managed decoder when the browser cannot decode.</summary>
public sealed class BrowserVideoDecoderTests
{
    /// <summary>The width of the pictures.</summary>
    private const int Width = 4;

    /// <summary>The height of the pictures.</summary>
    private const int Height = 2;

    /// <summary>The bytes of one picture's pixels.</summary>
    private const int PixelBytes = Width * Height * 4;

    /// <summary>The bytes of a packet.</summary>
    private const int PacketBytes = 3;

    /// <summary>When the packet's picture is shown.</summary>
    private const double Time = 0.5;

    /// <summary>The page's id of the picture.</summary>
    private const int Id = 7;

    /// <summary>The packets the browser is given before their pictures arrive.</summary>
    private const int MostOnTheWay = 4;

    /// <summary>What the page is asked when a picture is waited for.</summary>
    private const string Wait = "wait";

    /// <summary>Verifies a picture arrives after its packet, is copied from the page once, and is then no longer held.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Decode_GivesAPictureWhenItArrivesAndCopiesItOnce()
    {
        var page = new FakePageVideo();
        using var decoder = new BrowserVideoDecoder(page, Width, Height, static () => null);
        var output = new List<VideoFrame>();
        var pixels = new byte[PixelBytes];

        await decoder.WaitUntilReadyAsync(CancellationToken.None);
        decoder.Decode(Packet(), output);
        var before = output.Count;
        page.Arrive(new(Id, Width, Height, Time));
        decoder.Decode(Packet(), output);
        var picture = output[0];
        var copied = decoder.TryCopyPicture(picture, pixels);
        var again = decoder.TryCopyPicture(picture, pixels);
        decoder.Recycle(picture);

        using (Assert.Multiple())
        {
            await Assert.That(decoder.IsDecodedByBrowser).IsTrue();
            await Assert.That(before).IsEqualTo(0);
            await Assert.That(output).Count().IsEqualTo(1);
            await Assert.That(picture.Width).IsEqualTo(Width);
            await Assert.That(picture.Height).IsEqualTo(Height);
            await Assert.That(picture.Time).IsEqualTo(Time);
            await Assert.That(copied).IsTrue();
            await Assert.That(again).IsFalse();
            await Assert.That(Array.TrueForAll(pixels, static value => value == Id)).IsTrue();
            await Assert.That(string.Join(", ", page.Calls)).IsEqualTo($"decode {PacketBytes} {Time} True, decode {PacketBytes} {Time} True, copy {Id}");
        }
    }

    /// <summary>Verifies a picture the player does not show is dropped by the page, that a flush gives what arrived, and that a reset forgets what is held.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FlushRecycleAndReset_LetThePageForgetPictures()
    {
        var page = new FakePageVideo();
        using var decoder = new BrowserVideoDecoder(page, Width, Height, static () => null);
        var output = new List<VideoFrame>();

        await decoder.WaitUntilReadyAsync(CancellationToken.None);
        page.Arrive(new(Id, Width, Height, Time));
        page.Arrive(new(Id + 1, Width, Height, Time));
        decoder.Flush(output);
        decoder.Recycle(output[0]);
        decoder.Reset();
        var held = decoder.TryCopyPicture(output[1], new byte[PixelBytes]);
        await decoder.WaitUntilFinishedAsync(CancellationToken.None);

        using (Assert.Multiple())
        {
            await Assert.That(output).Count().IsEqualTo(1 + 1);
            await Assert.That(held).IsFalse();
            await Assert.That(string.Join(", ", page.Calls)).IsEqualTo($"drop {Id}, reset, finish");
        }
    }

    /// <summary>Verifies the reader is held back while the browser has its fill of packets, and not once a picture arrives or the browser fails.</summary>
    /// <param name="fails">Whether the browser's decoder fails while it is waited on, and otherwise a picture arrives.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task WaitUntilReady_HoldsTheReaderWhileTheBrowserIsFull(bool fails)
    {
        var page = new FakePageVideo { OnTheWay = MostOnTheWay };
        page.Waited = () =>
        {
            if (fails)
            {
                page.Failure = "failed";
                return;
            }

            page.Arrive(new(Id, Width, Height, Time));
        };
        using var decoder = new BrowserVideoDecoder(page, Width, Height, static () => null);

        await decoder.WaitUntilReadyAsync(CancellationToken.None);
        await decoder.WaitUntilReadyAsync(CancellationToken.None);

        // The second wait finds room, or a decoder that failed, and waits for nothing.
        await Assert.That(page.Calls.Count(static call => call == Wait)).IsEqualTo(1);
        await Assert.That(page.OnTheWay).IsEqualTo(fails ? MostOnTheWay : MostOnTheWay - 1);
    }

    /// <summary>Verifies a browser decoder that failed says so with the browser's reason, and that a packet given before the first wait is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Decode_ThrowsWhenTheBrowserFailedOrWasNotAsked()
    {
        var page = new FakePageVideo();
        using var decoder = new BrowserVideoDecoder(page, Width, Height, static () => null);
        var output = new List<VideoFrame>();

        await Assert.That(() => decoder.Decode(Packet(), output)).Throws<InvalidOperationException>();
        await decoder.WaitUntilReadyAsync(CancellationToken.None);
        page.Failure = "no such codec";

        using (Assert.Multiple())
        {
            await Assert.That(() => decoder.Decode(Packet(), output)).Throws<InvalidDataException>().WithMessageContaining(page.Failure);
            await Assert.That(() => decoder.Flush(output)).Throws<InvalidDataException>();
            await Assert.That(() => decoder.Decode(null!, output)).Throws<ArgumentNullException>();
            await Assert.That(() => decoder.Decode(Packet(), null!)).Throws<ArgumentNullException>();
            await Assert.That(() => decoder.Flush(null!)).Throws<ArgumentNullException>();
            await Assert.That(() => decoder.Recycle(null!)).Throws<ArgumentNullException>();
            await Assert.That(static () => new BrowserVideoDecoder(null!, Width, Height, static () => null)).Throws<ArgumentNullException>();
            await Assert.That(() => new BrowserVideoDecoder(page, Width, Height, null!)).Throws<ArgumentNullException>();
        }
    }

    /// <summary>Verifies a video the browser cannot decode goes to the managed decoder from its first packet, which is then the one asked for everything.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnsupportedVideo_IsDecodedByTheManagedDecoder()
    {
        var page = new FakePageVideo { IsSupported = false };
        var managed = new StandInVideoDecoder(Width, Height);
        var decoder = new BrowserVideoDecoder(page, Width, Height, () => managed);
        var output = new List<VideoFrame>();

        await decoder.WaitUntilReadyAsync(CancellationToken.None);
        decoder.Decode(Packet(), output);
        var copied = decoder.TryCopyPicture(output[0], new byte[PixelBytes]);
        decoder.Recycle(output[0]);
        decoder.Flush(output);
        decoder.Reset();
        await decoder.WaitUntilFinishedAsync(CancellationToken.None);
        decoder.Dispose();

        using (Assert.Multiple())
        {
            await Assert.That(decoder.IsDecodedByBrowser).IsFalse();
            await Assert.That(copied).IsFalse();
            await Assert.That(string.Join(", ", managed.Calls)).IsEqualTo("decode, recycle, flush, reset, dispose");
            await Assert.That(page.Calls).IsEmpty();
            await Assert.That(page.IsDisposed).IsTrue();
        }
    }

    /// <summary>Verifies a video neither the browser nor a managed decoder can decode is refused at the first wait.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnsupportedVideo_WithNoManagedDecoderIsRefused()
    {
        using var decoder = new BrowserVideoDecoder(new FakePageVideo { IsSupported = false }, Width, Height, static () => null);

        await Assert.That(async () => await decoder.WaitUntilReadyAsync(CancellationToken.None)).Throws<InvalidDataException>();
    }

    /// <summary>Makes a packet of a key picture.</summary>
    /// <returns>The packet.</returns>
    private static MediaPacket Packet()
    {
        var packet = new MediaPacket();
        packet.Begin(0, PacketBytes, Time, 0, true).Clear();
        return packet;
    }
}
