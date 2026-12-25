// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperCodecs;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Platform;
using HyperPresentation.Platform.Browser;
using HyperPresentation.Testing;

namespace HyperPresentation.BrowserRun;

/// <summary>
/// Checks the browser's own video decoder in a real page: a short video the browser itself encodes is given to the decoder the
/// platform makes, and every picture has to come back, in order, in the colour it was drawn.
/// </summary>
internal static class VideoDecodeChecks
{
    /// <summary>The width and height of the pictures.</summary>
    private const int Side = 64;

    /// <summary>The number of pictures.</summary>
    private const int Frames = 6;

    /// <summary>The bytes of one pixel.</summary>
    private const int PixelBytes = 4;

    /// <summary>Where red is in a pixel, after blue and green.</summary>
    private const int RedAt = 2;

    /// <summary>The least a colour that is fully on may come back as, since the codec is not exact.</summary>
    private const int On = 180;

    /// <summary>The most a colour that is off may come back as.</summary>
    private const int Off = 80;

    /// <summary>Runs the check and writes its line, which says so when the browser cannot encode the video to decode.</summary>
    /// <param name="report">The report.</param>
    /// <returns>A task that completes when the check has run.</returns>
    internal static async Task RunAllAsync(BrowserRunReport report)
    {
        var packets = await PageMethods.EncodeVideoAsync(Side, Side, Frames);
        if (packets < 0)
        {
            report.Missing(BrowserRunChecks.PageDecodesVideoWithBrowser, "This browser cannot encode the VP8 video the check decodes.");
            return;
        }

        await report.RunAsync(BrowserRunChecks.PageDecodesVideoWithBrowser, () => DecodesAsync(packets));
    }

    /// <summary>Decodes the encoded video with the decoder the platform makes for it.</summary>
    /// <param name="packets">The number of packets the page holds.</param>
    /// <returns>A task that completes when the check has run.</returns>
    private static async Task DecodesAsync(int packets)
    {
        Expect.That(packets == Frames, $"The browser should encode {Frames} packets, not {packets}.");
        var track = new MediaTrack(0, MediaTrackKind.Video, MediaCodec.Vp8, 0, 0, 0, Side, Side, default);
        using var decoder = PlatformHost.CreateMedia().CreateHardwareDecoder(track, out var reason);
        Expect.That(decoder is BrowserVideoDecoder, $"The platform should make the browser's decoder for VP8, but said: {reason}");
        var deferred = (IDeferredVideoDecoder)decoder!;
        var packet = new MediaPacket();
        var pictures = new List<VideoFrame>();
        var reds = new List<bool>();
        var times = new List<double>();
        for (var at = 0; at < packets; at++)
        {
            await deferred.WaitUntilReadyAsync(CancellationToken.None);
            PageMethods.ReadEncoded(at, packet.Begin(0, PageMethods.EncodedSize(at), PageMethods.EncodedTime(at), 0, PageMethods.EncodedIsKey(at)));
            decoder!.Decode(packet, pictures);
            Take(decoder, deferred, pictures, reds, times);
        }

        await deferred.WaitUntilFinishedAsync(CancellationToken.None);
        decoder!.Flush(pictures);
        Take(decoder, deferred, pictures, reds, times);

        Expect.That(((BrowserVideoDecoder)decoder).IsDecodedByBrowser, "The browser should decode VP8 itself.");
        Expect.That(reds.Count == Frames, $"Every one of {Frames} pictures should come back, not {reds.Count}.");
        for (var at = 0; at < reds.Count; at++)
        {
            Expect.That(reds[at] == (at % (1 + 1) == 0), $"Picture {at} should be {(at % (1 + 1) == 0 ? "red" : "blue")}.");
            Expect.That(Math.Abs(times[at] - PageMethods.EncodedTime(at)) < 1.0 / On, $"Picture {at} should keep its time, not be at {times[at]}.");
        }
    }

    /// <summary>Copies each picture that arrived from the page, notes its colour and time, and gives it back to the decoder.</summary>
    /// <param name="decoder">The decoder.</param>
    /// <param name="deferred">The decoder, as the one that holds the pictures' pixels.</param>
    /// <param name="pictures">The pictures that arrived, emptied here.</param>
    /// <param name="reds">Receives whether each picture is red, and otherwise blue.</param>
    /// <param name="times">Receives each picture's time.</param>
    private static void Take(VideoDecoder decoder, IDeferredVideoDecoder deferred, List<VideoFrame> pictures, List<bool> reds, List<double> times)
    {
        foreach (var picture in pictures)
        {
            var pixels = new byte[picture.Width * picture.Height * PixelBytes];
            Expect.That(deferred.TryCopyPicture(picture, pixels), "The browser's decoder should hand each picture over as pixels.");
            var middle = pixels.AsSpan(((picture.Height / (1 + 1) * picture.Width) + (picture.Width / (1 + 1))) * PixelBytes, PixelBytes);
            var (blue, red) = (middle[0], middle[RedAt]);
            Expect.That((red > On && blue < Off) || (blue > On && red < Off), $"A picture should be red or blue, not red {red} and blue {blue}.");
            Expect.That(middle[PixelBytes - 1] == byte.MaxValue, "A picture of a video should not be see-through.");
            reds.Add(red > On);
            times.Add(picture.Time);
            decoder.Recycle(picture);
        }

        pictures.Clear();
    }
}
