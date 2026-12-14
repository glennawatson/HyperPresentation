// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Layout;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>When a GPU backend sets its scissor again.</summary>
public sealed class PixelClipTests
{
    /// <summary>The largest offset of a generated clip, small so equal clips come up often.</summary>
    private const int Offsets = 3;

    /// <summary>The side of every generated clip.</summary>
    private const int Side = 2;

    /// <summary>Verifies that the scissor changes exactly when the run's clip is not the one set, with none set or none wanted counting as a clip.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Changed_OnlyWhenTheClipDiffers()
    {
        var checkedCases = 0;
        var clip = Gen.Select(Gen.Int[0, Offsets], Gen.Int[0, Offsets], static (x, y) => new LayoutRect(x, y, Side, Side)).Nullable();
        Gen.Select(clip, clip, Gen.Bool).Sample(
            (bound, next, same) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var wanted = same ? bound : next;
                var differs = bound.HasValue != wanted.HasValue || (bound.HasValue && bound.Value != wanted!.Value);
                return PixelClip.Changed(bound, wanted) == differs;
            },
            iter: FuzzCounts.Iterations);

        using (Assert.Multiple())
        {
            await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
            await Assert.That(PixelClip.Changed(null, null)).IsFalse();
            await Assert.That(PixelClip.Changed(null, new LayoutRect(0, 0, 1, 1))).IsTrue();
            await Assert.That(PixelClip.Changed(new LayoutRect(0, 0, 1, 1), null)).IsTrue();
        }
    }
}
