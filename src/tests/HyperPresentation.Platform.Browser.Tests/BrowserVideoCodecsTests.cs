// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperCodecs;
using HyperPresentation.Testing;

namespace HyperPresentation.Platform.Browser.Tests;

/// <summary>Checks how a video track is named for a browser's decoder, and which tracks a browser is asked for at all.</summary>
public sealed class BrowserVideoCodecsTests
{
    /// <summary>The width of the pictures.</summary>
    private const int Width = 320;

    /// <summary>The height of the pictures.</summary>
    private const int Height = 240;

    /// <summary>The most bytes in a fuzzed record.</summary>
    private const int MostBytes = 8;

    /// <summary>The length of an H.264 name: <c>avc1.</c> and six hexadecimal digits.</summary>
    private const int AvcNameLength = 11;

    /// <summary>An H.264 configuration record: version 1, high profile, no constraints, level 3.1.</summary>
    private static readonly byte[] AvcRecord = [1, 0x64, 0x00, 0x1F, 0xFF];

    /// <summary>An AV1 configuration record: profile 1, level 8, high tier, twelve bits.</summary>
    private static readonly byte[] DeepAv1Record = [0x81, 0x28, 0xE0];

    /// <summary>An AV1 configuration record: profile 0, level 4, main tier, ten bits.</summary>
    private static readonly byte[] TenBitAv1Record = [0x81, 0x04, 0x40];

    /// <summary>An AV1 configuration record: profile 0, level 4, main tier, eight bits.</summary>
    private static readonly byte[] PlainAv1Record = [0x81, 0x04, 0x00];

    /// <summary>Verifies each codec a browser decodes is named as the browser names it, with what the codec needs first.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SettingsOf_NamesTheCodecsABrowserDecodes()
    {
        var avc = BrowserVideoCodecs.SettingsOf(Track(MediaCodec.H264, AvcRecord));

        using (Assert.Multiple())
        {
            await Assert.That(avc).IsEqualTo(new BrowserVideoSettings("avc1.64001f", Width, Height, AvcRecord));
            await Assert.That(BrowserVideoCodecs.SettingsOf(Track(MediaCodec.Vp8, []))?.Codec).IsEqualTo("vp8");
            await Assert.That(BrowserVideoCodecs.SettingsOf(Track(MediaCodec.Vp9, []))?.Codec).IsEqualTo("vp09.00.10.08");
            await Assert.That(BrowserVideoCodecs.SettingsOf(Track(MediaCodec.Av1, []))?.Codec).IsEqualTo("av01.0.04M.08");
            await Assert.That(BrowserVideoCodecs.SettingsOf(Track(MediaCodec.Av1, DeepAv1Record))?.Codec).IsEqualTo("av01.1.08H.12");
            await Assert.That(BrowserVideoCodecs.SettingsOf(Track(MediaCodec.Av1, TenBitAv1Record))?.Codec).IsEqualTo("av01.0.04M.10");
            await Assert.That(BrowserVideoCodecs.SettingsOf(Track(MediaCodec.Av1, PlainAv1Record))?.Codec).IsEqualTo("av01.0.04M.08");
        }
    }

    /// <summary>Verifies a track a browser is not asked for gives nothing: another codec, H.264 with no record, and a track with no size.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SettingsOf_GivesNothingForWhatABrowserIsNotAskedFor()
    {
        using (Assert.Multiple())
        {
            await Assert.That(BrowserVideoCodecs.SettingsOf(Track(MediaCodec.MotionJpeg, []))).IsNull();
            await Assert.That(BrowserVideoCodecs.SettingsOf(Track(MediaCodec.H264, []))).IsNull();
            await Assert.That(BrowserVideoCodecs.SettingsOf(Track(MediaCodec.H264, [0, 1, 1, 1]))).IsNull();
            await Assert.That(BrowserVideoCodecs.SettingsOf(new(0, MediaTrackKind.Video, MediaCodec.Vp8, 0, 0, 0, 0, Height, default))).IsNull();
            await Assert.That(BrowserVideoCodecs.SettingsOf(new(0, MediaTrackKind.Video, MediaCodec.Vp8, 0, 0, 0, Width, 0, default))).IsNull();
            await Assert.That(static () => BrowserVideoCodecs.SettingsOf(null!)).Throws<ArgumentNullException>();
        }
    }

    /// <summary>Fuzzes the names: any record gives an AV1 name a browser can read, and an H.264 name of the one length or none.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyRecord_GivesANameABrowserCanRead() =>
        Gen.Byte.Array[0, MostBytes].Sample(
            static record =>
            {
                var av1 = BrowserVideoCodecs.Av1Name(record);
                var avc = BrowserVideoCodecs.AvcName(record);
                return av1.StartsWith("av01.", StringComparison.Ordinal)
                    && av1.Split('.').Length == AvcRecord.Length - 1
                    && (avc is null || (avc.Length == AvcNameLength && avc.StartsWith("avc1.", StringComparison.Ordinal)));
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Makes a video track.</summary>
    /// <param name="codec">The codec.</param>
    /// <param name="record">The track's configuration record.</param>
    /// <returns>The track.</returns>
    private static MediaTrack Track(MediaCodec codec, byte[] record) => new(0, MediaTrackKind.Video, codec, 0, 0, 0, Width, Height, record);
}
