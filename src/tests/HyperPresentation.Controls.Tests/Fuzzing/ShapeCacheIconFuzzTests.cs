// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Icons;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Fuzzes the icon side of <see cref="ShapeCache"/>: icons, eviction, counts, bytes, the factory and dispose, and the <see cref="IconKey"/> record.</summary>
public sealed class ShapeCacheIconFuzzTests
{
    /// <summary>The most icons a case looks up.</summary>
    private const int MostLookups = 24;

    /// <summary>The most images a case opens.</summary>
    private const int MostImages = 4;

    /// <summary>Verifies that an icon key gives the same tile until its image is evicted, that the count is the distinct keys, and that evicting an image lets go of exactly its keys.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Icon_AnyLookupsAndEvictions_KeepOneTilePerKeyAndLetGoOfAnImagesKeys()
    {
        var sizes = BakedSamples.Sizes();
        var checkedCases = 0;
        Gen.Select(BakedSamples.Images.Array[1, MostImages], Lookup.Gen(MostImages, sizes.Length, BakedSamples.Colors.Length).Array[0, MostLookups], Gen.Int[0, MostImages - 1]).Sample(
            (images, lookups, evicted) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var factory = new CpuSurfaceFactory();
                var cache = new ShapeCache(factory);
                var given = new Dictionary<IconKey, IRenderSurface>();
                foreach (var lookup in lookups)
                {
                    var image = images[lookup.Image % images.Length];
                    var key = new IconKey(image, sizes[lookup.Size], image.ColorFor(BakedSamples.Colors[lookup.Color]));
                    var tile = cache.Icon(key);
                    if (given.TryGetValue(key, out var earlier) && !ReferenceEquals(earlier, tile))
                    {
                        return false;
                    }

                    given[key] = tile;
                }

                var counted = cache.IconCount == given.Count && cache.Surfaces == factory && (given.Count == 0 || cache.IconBytes > 0);
                var target = images[evicted % images.Length];
                var removed = cache.EvictIcon(target.Id);
                var expected = given.Keys.Count(key => key.Image.Id == target.Id);
                var after = cache.IconCount == given.Count - expected;
                cache.Dispose();
                cache.Dispose();
                return counted && removed == expected && after;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that an icon key reads back what it was given and compares by value.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task IconKey_AnyParts_ReadBackAndCompareByValue()
    {
        var checkedCases = 0;
        Gen.Select(BakedSamples.Images, FuzzValues.Int, Gen.UInt).Sample(
            (image, size, color) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var key = new IconKey(image, size, color);
                return key.Image.Equals(image) && key.Size == size && key.Color == color && key == new IconKey(image, size, color) && key != key with { Size = unchecked(size + 1) };
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>One icon lookup: which image, size and colour.</summary>
    /// <param name="Image">Which image.</param>
    /// <param name="Size">Which of the baked sizes.</param>
    /// <param name="Color">Which colour.</param>
    private sealed record Lookup(int Image, int Size, int Color)
    {
        /// <summary>Makes a generator of lookups.</summary>
        /// <param name="images">The images there are.</param>
        /// <param name="sizes">The sizes there are.</param>
        /// <param name="colors">The colours there are.</param>
        /// <returns>The generator.</returns>
        internal static Gen<Lookup> Gen(int images, int sizes, int colors) => CsCheck.Gen.Select(
            CsCheck.Gen.Int[0, images - 1],
            CsCheck.Gen.Int[0, sizes - 1],
            CsCheck.Gen.Int[0, colors - 1],
            static (image, size, color) => new Lookup(image, size, color));
    }
}
