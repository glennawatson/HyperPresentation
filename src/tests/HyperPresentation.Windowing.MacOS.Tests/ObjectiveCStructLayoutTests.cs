// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using CsCheck;
using HyperPresentation.Rendering.Metal.Interop;
using HyperPresentation.Rendering.Metal.ObjectiveC;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// That the structures passed by value to Objective-C messages have the C layouts Apple's headers declare on a 64 bit Mac:
/// <c>CGPoint</c> and <c>CGSize</c> two <c>CGFloat</c> doubles, <c>CGRect</c> a point then a size, <c>CFRange</c> two <c>CFIndex</c>
/// longs, <c>MTLRegion</c> an origin and a size of three <c>NSUInteger</c> each, and <c>MTLClearColor</c> four doubles. Each value is
/// written as bytes and read back at the offsets the header gives.
/// </summary>
public sealed class ObjectiveCStructLayoutTests
{
    /// <summary>The bytes of a double, a <c>CGFloat</c> on a 64 bit Mac.</summary>
    private const int DoubleBytes = sizeof(double);

    /// <summary>The bytes of a 64 bit integer, a <c>CFIndex</c> or <c>NSUInteger</c> on a 64 bit Mac.</summary>
    private const int LongBytes = sizeof(long);

    /// <summary>The fields of a <c>CGRect</c>, <c>MTLClearColor</c> and like structures of four.</summary>
    private const int FourFields = 4;

    /// <summary>The fields of a <c>CGPoint</c> or <c>CGSize</c>.</summary>
    private const int PairFields = 2;

    /// <summary>The fields of an <c>MTLRegion</c>.</summary>
    private const int RegionFields = 6;

    /// <summary>Verifies the sizes: 16 bytes for a point, a size and a range, 32 for a rectangle and a clear colour, 48 for a region.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Sizes_MatchTheHeaders()
    {
        using (Assert.Multiple())
        {
            await Assert.That(Unsafe.SizeOf<CoreGraphicsPoint>()).IsEqualTo(DoubleBytes + DoubleBytes);
            await Assert.That(Unsafe.SizeOf<CoreGraphicsSize>()).IsEqualTo(DoubleBytes + DoubleBytes);
            await Assert.That(Unsafe.SizeOf<CoreGraphicsRect>()).IsEqualTo(DoubleBytes * FourFields);
            await Assert.That(Unsafe.SizeOf<CoreFoundationRange>()).IsEqualTo(LongBytes + LongBytes);
            await Assert.That(Unsafe.SizeOf<MetalClearColor>()).IsEqualTo(DoubleBytes * FourFields);
            await Assert.That(Unsafe.SizeOf<MetalRegion>()).IsEqualTo(LongBytes * RegionFields);
        }
    }

    /// <summary>Verifies that a whole region starts at the origin and is one deep.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WholeRegion_StartsAtTheOriginOneDeep()
    {
        const int width = 640;
        const int height = 480;

        MetalRegion whole = new(0, 0, 0, width, height, 1);

        await Assert.That(MetalRegion.Whole(width, height)).IsEqualTo(whole);
    }

    /// <summary>Verifies that for any values, the floating point structures put each field at the offset of its place in the header.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDoubles_SitInHeaderOrder()
    {
        var checkedCases = 0;
        Gen.Double.Array[FourFields].Sample(
            values =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var rect = DoublesOf(new CoreGraphicsRect(values[0], values[1], values[2], values[3]));
                var color = DoublesOf(new MetalClearColor(values[0], values[1], values[2], values[3]));
                var point = DoublesOf(new CoreGraphicsPoint(values[0], values[1]));
                var size = DoublesOf(new CoreGraphicsSize(values[2], values[3]));
                return SameBits(rect, values) && SameBits(color, values) && SameBits(point, values[..PairFields]) && SameBits(size, values[PairFields..]);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that for any values, the integer structures put each field at the offset of its place in the header.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyIntegers_SitInHeaderOrder()
    {
        var checkedCases = 0;
        Gen.ULong.Array[RegionFields].Sample(
            values =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var region = MemoryMarshal.Cast<MetalRegion, ulong>([new MetalRegion(values[0], values[1], values[2], values[3], values[4], values[5])]);
                var range = MemoryMarshal.Cast<CoreFoundationRange, long>([new CoreFoundationRange((long)values[0], (long)values[1])]);
                return region.SequenceEqual(values) && range[0] == (long)values[0] && range[1] == (long)values[1];
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Reads a structure's bytes as doubles.</summary>
    /// <typeparam name="T">The structure.</typeparam>
    /// <param name="value">The value.</param>
    /// <returns>The doubles in memory order.</returns>
    private static double[] DoublesOf<T>(T value)
        where T : unmanaged => [.. MemoryMarshal.Cast<T, double>([value])];

    /// <summary>Tells whether two runs of doubles have the same bits, so a NaN compares equal to itself.</summary>
    /// <param name="read">The doubles read back.</param>
    /// <param name="written">The doubles written.</param>
    /// <returns><see langword="true"/> when every bit matches.</returns>
    private static bool SameBits(double[] read, double[] written) =>
        MemoryMarshal.Cast<double, long>(read).SequenceEqual(MemoryMarshal.Cast<double, long>(written));
}
