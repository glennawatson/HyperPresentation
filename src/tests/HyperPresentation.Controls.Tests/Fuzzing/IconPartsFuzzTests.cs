// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using CsCheck;
using HyperPresentation.Controls.Icons;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Fuzzes the header of <see cref="BakedLayout"/>, <see cref="IconLease"/> and <see cref="IconRaster.Write"/>.</summary>
public sealed class IconPartsFuzzTests
{
    /// <summary>Where the header holds the version.</summary>
    private const int VersionAt = 4;

    /// <summary>Where the header holds the kind.</summary>
    private const int KindAt = 7;

    /// <summary>The bytes of a pixel.</summary>
    private const int PixelBytes = 4;

    /// <summary>The largest size an icon is drawn at.</summary>
    private const int MostSide = 40;

    /// <summary>The most names a lease holds.</summary>
    private const int MostNames = 4;

    /// <summary>Verifies that a baked icon carries the version and the kind it was made with, and that any other value of either is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Header_AnyOtherVersionOrKind_IsRefused()
    {
        var checkedCases = 0;
        var mask = BakedSamples.SquareMask(BakedSamples.Target);
        var picture = BakedSamples.RedPicture(BakedSamples.Target);
        Gen.Select(Gen.Bool, Gen.UShort, Gen.Byte).Sample(
            (isMask, version, kind) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                byte[] baked = [.. (isMask ? mask : picture)];
                var made = baked[KindAt] == (isMask ? BakedLayout.MaskKind : BakedLayout.BitmapKind)
                    && BinaryPrimitives.ReadUInt16LittleEndian(baked.AsSpan(VersionAt)) == BakedLayout.Version
                    && BakedLayout.Check(baked, BakedSamples.Target, out var header) is null && header.IsMask == isMask;
                BinaryPrimitives.WriteUInt16LittleEndian(baked.AsSpan(VersionAt), version);
                var versionRead = BakedLayout.Check(baked, BakedSamples.Target, out _) is null == (version == BakedLayout.Version);
                BinaryPrimitives.WriteUInt16LittleEndian(baked.AsSpan(VersionAt), (ushort)BakedLayout.Version);
                baked[KindAt] = kind;
                var unknown = kind != BakedLayout.MaskKind && kind != BakedLayout.BitmapKind;
                return made && versionRead && (!unknown || BakedLayout.Check(baked, BakedSamples.Target, out _) is not null);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a lease holds its names and reads as released from the first disposal on.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task IconLease_AnyNamesAndDisposals_IsReleasedFromTheFirstOne()
    {
        var checkedCases = 0;
        using var icons = new IconSet(BakedSamples.Target);
        Gen.Select(Gen.String.Array[0, MostNames], Gen.Int[1, MostNames]).Sample(
            (names, disposals) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var lease = new IconLease(icons, names);
                var held = !lease.IsReleased && lease.Names == names;
                for (var i = 0; i < disposals; i++)
                {
                    lease.Dispose();
                    held &= lease.IsReleased;
                }

                return held;
            },
            iter: FuzzCounts.Iterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that an icon is written only into a square of a size it was baked at, the same each time.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task IconRasterWrite_AnyTarget_NeedsItsOwnSize()
    {
        var checkedCases = 0;
        var sizes = BakedSamples.Sizes();
        var side = Gen.OneOf(Gen.Int[1, MostSide], Gen.Int[0, sizes.Length - 1].Select(at => sizes[at]));
        Gen.Select(BakedSamples.Images, side, side, side, Gen.UInt).Sample(
            (image, size, width, height, color) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var key = new IconKey(image, size, color);
                var first = new byte[width * height * PixelBytes];
                var second = new byte[first.Length];
                var wrote = IconRaster.Write(new(first, width, height, width * PixelBytes), key);
                _ = IconRaster.Write(new(second, width, height, width * PixelBytes), key);
                var fits = width == size && height == size && Array.IndexOf(sizes, size) >= 0;
                return (fits ? wrote : !wrote && !first.AsSpan().ContainsAnyExcept((byte)0)) && first.AsSpan().SequenceEqual(second);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }
}
