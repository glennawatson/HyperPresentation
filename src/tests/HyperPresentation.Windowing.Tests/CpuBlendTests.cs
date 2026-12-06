// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Cpu;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks the pixel mixing helpers on rows too short for a whole vector, and on a weight of nothing.</summary>
public sealed class CpuBlendTests
{
    /// <summary>The bytes of one pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The pixels of a short row, fewer than a vector holds.</summary>
    private const int ShortRow = 2;

    /// <summary>The pixels of a row longer than a vector.</summary>
    private const int LongRow = 11;

    /// <summary>The value of the upper row's bytes.</summary>
    private const byte Upper = 0x30;

    /// <summary>The value of the lower row's bytes.</summary>
    private const byte Lower = 0x90;

    /// <summary>Verifies that rows are checked for being opaque, short or long, and one clear alpha byte anywhere makes a row not opaque.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsOpaque_ChecksRowsOfAnyLength()
    {
        var shortRow = Opaque(ShortRow);
        var longRow = Opaque(LongRow);
        var shortClear = Opaque(ShortRow);
        shortClear[(ShortRow * BytesPerPixel) - 1] = 0;
        var longClear = Opaque(LongRow);
        longClear[(LongRow * BytesPerPixel) - 1] = 0;

        await Assert.That(CpuBlend.IsOpaque(shortRow)).IsTrue();
        await Assert.That(CpuBlend.IsOpaque(longRow)).IsTrue();
        await Assert.That(CpuBlend.IsOpaque(shortClear)).IsFalse();
        await Assert.That(CpuBlend.IsOpaque(longClear)).IsFalse();
    }

    /// <summary>Verifies that a mix with no weight toward the lower row copies the upper row.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MixRows_WithNoWeight_CopiesTheUpperRow()
    {
        var to = new byte[LongRow * BytesPerPixel];
        var upper = new byte[to.Length];
        var lower = new byte[to.Length];
        upper.AsSpan().Fill(Upper);
        lower.AsSpan().Fill(Lower);

        CpuBlend.MixRows(to, upper, lower, 0);

        await Assert.That(to.AsSpan().SequenceEqual(upper)).IsTrue();
    }

    /// <summary>Makes a row of opaque pixels.</summary>
    /// <param name="pixels">The number of pixels.</param>
    /// <returns>The row.</returns>
    private static byte[] Opaque(int pixels)
    {
        var row = new byte[pixels * BytesPerPixel];
        row.AsSpan().Fill(byte.MaxValue);
        return row;
    }
}
