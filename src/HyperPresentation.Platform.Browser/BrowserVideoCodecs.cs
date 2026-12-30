// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using HyperCodecs;

namespace HyperPresentation.Platform.Browser;

/// <summary>
/// Names a video track the way a browser's decoder wants it named. Only the codecs every current browser decodes are named:
/// H.264, VP8, VP9 and AV1. Any other is left to the managed decoders.
/// </summary>
public static class BrowserVideoCodecs
{
    /// <summary>The bytes of an H.264 configuration record that are read: its version, profile, compatibility and level.</summary>
    private const int AvcRecordStart = 4;

    /// <summary>The version every H.264 configuration record has.</summary>
    private const byte AvcRecordVersion = 1;

    /// <summary>Where the profile is in an H.264 configuration record.</summary>
    private const int AvcProfileAt = 1;

    /// <summary>Where the level is in an H.264 configuration record.</summary>
    private const int AvcLevelAt = 3;

    /// <summary>The bytes of an AV1 configuration record that are read: its marker, profile and level, and tier and depth.</summary>
    private const int Av1RecordStart = 3;

    /// <summary>The first byte of every AV1 configuration record: a marker bit and version 1.</summary>
    private const byte Av1RecordMarker = 0x81;

    /// <summary>How far the profile is shifted in an AV1 record's second byte.</summary>
    private const int Av1ProfileShift = 5;

    /// <summary>The bits of an AV1 record's second byte that hold the level.</summary>
    private const int Av1LevelMask = 0x1F;

    /// <summary>The bit of an AV1 record's third byte that says the high tier.</summary>
    private const int Av1HighTier = 0x80;

    /// <summary>The bit of an AV1 record's third byte that says more than eight bits a sample.</summary>
    private const int Av1HighDepth = 0x40;

    /// <summary>The bit of an AV1 record's third byte that says twelve bits a sample.</summary>
    private const int Av1TwelveBit = 0x20;

    /// <summary>Eight bits a sample.</summary>
    private const int EightBits = 8;

    /// <summary>Ten bits a sample.</summary>
    private const int TenBits = 10;

    /// <summary>Twelve bits a sample.</summary>
    private const int TwelveBits = 12;

    /// <summary>VP9 with no record to say more: profile 0, eight bits, at a level a browser takes any size under.</summary>
    private const string PlainVp9 = "vp09.00.10.08";

    /// <summary>AV1 with no record to say more: the main profile, eight bits, main tier.</summary>
    private const string PlainAv1 = "av01.0.04M.08";

    /// <summary>Gets what a browser's decoder is told of a track.</summary>
    /// <param name="track">The video track.</param>
    /// <returns>The settings, or <see langword="null"/> for a codec no browser's decoder is asked for, or a track that says too little of itself.</returns>
    public static BrowserVideoSettings? SettingsOf(MediaTrack track)
    {
        ArgumentNullException.ThrowIfNull(track);
        if (track.Width <= 0 || track.Height <= 0)
        {
            return null;
        }

        var record = track.Configuration.Span;
        return track.Codec switch
        {
            MediaCodec.H264 when AvcName(record) is { } name => new(name, track.Width, track.Height, track.Configuration),
            MediaCodec.Vp8 => new("vp8", track.Width, track.Height, default),
            MediaCodec.Vp9 => new(PlainVp9, track.Width, track.Height, default),
            MediaCodec.Av1 => new(Av1Name(record), track.Width, track.Height, default),
            _ => null,
        };
    }

    /// <summary>Names H.264 by the profile and level its configuration record gives, which a browser needs to pick a decoder.</summary>
    /// <param name="record">The track's configuration record.</param>
    /// <returns>The name, or <see langword="null"/> when the track has no such record, as a stream with its settings in its packets has none.</returns>
    public static string? AvcName(ReadOnlySpan<byte> record) =>
        record.Length < AvcRecordStart || record[0] != AvcRecordVersion
            ? null
            : string.Create(CultureInfo.InvariantCulture, $"avc1.{record[AvcProfileAt]:x2}{record[AvcProfileAt + 1]:x2}{record[AvcLevelAt]:x2}");

    /// <summary>Names AV1 by the profile, level, tier and depth its configuration record gives.</summary>
    /// <param name="record">The track's configuration record.</param>
    /// <returns>The name, which is the plainest AV1 when the track has no such record.</returns>
    public static string Av1Name(ReadOnlySpan<byte> record)
    {
        if (record.Length < Av1RecordStart || record[0] != Av1RecordMarker)
        {
            return PlainAv1;
        }

        var profile = record[1] >> Av1ProfileShift;
        var level = record[1] & Av1LevelMask;
        var flags = record[Av1RecordStart - 1];
        var tier = (flags & Av1HighTier) != 0 ? 'H' : 'M';
        var twelve = (flags & Av1TwelveBit) != 0 ? TwelveBits : TenBits;
        var depth = (flags & Av1HighDepth) != 0 ? twelve : EightBits;
        return string.Create(CultureInfo.InvariantCulture, $"av01.{profile}.{level:D2}{tier}.{depth:D2}");
    }
}
