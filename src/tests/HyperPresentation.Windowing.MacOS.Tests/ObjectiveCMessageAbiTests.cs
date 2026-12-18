// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Numerics;
using CsCheck;
using HyperPresentation.Rendering.Metal.Interop;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// The decision the message layer makes before a native call: whether memory holds the region Metal copies, so Metal never reads
/// or writes past it.
/// </summary>
public sealed class ObjectiveCMessageAbiTests
{
    /// <summary>The bytes of a BGRA pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>Verifies that memory exactly the size of a region passes, and one byte short of a line or of the memory is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CheckRoom_RefusesShortMemory()
    {
        const int width = 3;
        const int height = 2;
        const int line = width * BytesPerPixel;
        var region = MetalRegion.Whole(width, height);

        MetalObjects.CheckRoom(region, line * height, line);

        using (Assert.Multiple())
        {
            await Assert.That(() => MetalObjects.CheckRoom(region, (line * height) - 1, line)).Throws<ArgumentOutOfRangeException>();
            await Assert.That(() => MetalObjects.CheckRoom(region, line * height, line - 1)).Throws<ArgumentOutOfRangeException>();
            await Assert.That(() => MetalObjects.CheckRoom(region, -1, line)).Throws<ArgumentOutOfRangeException>();
        }
    }

    /// <summary>
    /// Verifies that for any region, memory size and line length, including sizes whose products overflow 64 bits, the check passes
    /// exactly when the line holds the width and the memory holds every line, as arbitrary precision arithmetic says.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRegion_PassesOnlyWhenTheMemoryHoldsIt()
    {
        var checkedCases = 0;
        var side = Gen.Frequency((FuzzCounts.Common, Gen.ULong[0, 64]), (FuzzCounts.Rare, Gen.ULong));
        Gen.Select(side, side, Gen.Int[-1, 4096], Gen.ULong[0, 512], static (width, height, bytes, line) => new RoomCase(width, height, bytes, line)).Sample(
            room =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var fits = room.Bytes >= 0
                    && new BigInteger(room.Line) >= new BigInteger(room.Width) * BytesPerPixel
                    && new BigInteger(room.Bytes) >= new BigInteger(room.Line) * room.Height;
                try
                {
                    MetalObjects.CheckRoom(new(0, 0, 0, room.Width, room.Height, 1), room.Bytes, (nuint)room.Line);
                    return fits;
                }
                catch (ArgumentOutOfRangeException)
                {
                    return !fits;
                }
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>One generated room check.</summary>
    /// <param name="Width">The region width.</param>
    /// <param name="Height">The region height.</param>
    /// <param name="Bytes">The bytes of the memory.</param>
    /// <param name="Line">The bytes of one line.</param>
    private sealed record RoomCase(ulong Width, ulong Height, int Bytes, ulong Line);
}
