// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Testing;

namespace HyperPresentation.Core.Tests;

/// <summary>Checks that a render target takes exactly the sizes its pixels can hold, however large the numbers.</summary>
public sealed class RenderTargetFuzzTests
{
    /// <summary>The bytes of one pixel.</summary>
    private const int PixelBytes = 4;

    /// <summary>The most bytes of pixels generated.</summary>
    private const int MostBytes = 256;

    /// <summary>The largest small size generated, which a buffer of <see cref="MostBytes"/> can hold.</summary>
    private const int SmallSize = 10;

    /// <summary>Gets a size: mostly small, sometimes zero, negative or near the largest number, where products overflow.</summary>
    private static Gen<int> Size { get; } = Gen.Frequency(
        (FuzzCounts.Common, Gen.Int[0, SmallSize]),
        (FuzzCounts.Rare, Gen.OneOf(Gen.Int, Gen.Int[int.MaxValue / PixelBytes, int.MaxValue], Gen.Int[int.MinValue, -1])));

    /// <summary>Verifies that a target is made exactly when the sizes are positive, the stride holds a row and the pixels hold every row.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Constructor_TakesExactlyTheSizesThePixelsHold()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, MostBytes], Size, Size, Size).Sample(
            (bytes, width, height, stride) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var fits = width > 0 && height > 0 && stride >= (long)width * PixelBytes && bytes >= (long)stride * height;
                try
                {
                    var target = new RenderTarget(new byte[bytes], width, height, stride);
                    return fits && target.Width == width && target.Height == height && target.Stride == stride && target.Pixels.Length == bytes;
                }
                catch (ArgumentOutOfRangeException)
                {
                    return !fits;
                }
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }
}
