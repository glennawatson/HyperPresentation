// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Fonts;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives the CFF INDEX reader indexes built by an independent encoder, damaged indexes and any position.</summary>
public sealed class CffIndexFuzzTests
{
    /// <summary>The most objects in a generated index.</summary>
    private const int MostObjects = 5;

    /// <summary>The most bytes in a generated object.</summary>
    private const int MostObjectBytes = 6;

    /// <summary>The bytes that come after an index, which reading it must leave alone.</summary>
    private const int Trailer = 3;

    /// <summary>Gets lists of objects.</summary>
    private static Gen<byte[][]> Objects { get; } = Gen.Byte.Array[0, MostObjectBytes].Array[0, MostObjects];

    /// <summary>Verifies an index built by the font builder is read back with every object, and ends where the builder ended it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyObjects_AreReadBackAsBuilt()
    {
        var cases = new CaseCount();
        Gen.Select(Objects, Gen.Int[0, Trailer]).Sample(
            (objects, lead) =>
            {
                _ = cases.Add();
                var built = CffFontBuilder.Index(objects);
                byte[] data = [.. new byte[lead], .. built, .. new byte[Trailer]];
                var index = CffIndex.Read(data, lead, out var end);
                var same = index.Count == objects.Length && end == lead + built.Length;
                for (var i = 0; i < objects.Length; i++)
                {
                    same &= index.Get(data, i).SequenceEqual(objects[i]);
                }

                return same && index.Get(data, objects.Length).IsEmpty && index.Get(data, -1).IsEmpty && index.Get(data, int.MinValue).IsEmpty;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies damaged indexes and any position either read to the end of every object or fail as a bad font, and nothing else is thrown.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDamagedIndex_IsReadOrFailsAsABadFont()
    {
        var cases = new CaseCount();
        var valid = Objects.Select(CffFontBuilder.Index);
        Gen.Select(DamagedBytes.Of(valid), FuzzValues.Int).Sample(
            (data, position) =>
            {
                _ = cases.Add();
                try
                {
                    var index = CffIndex.Read(data, position, out var end);
                    for (var i = 0; i < index.Count; i++)
                    {
                        _ = index.Get(data, i).Length;
                    }

                    return end >= 0 && end <= data.Length && position >= 0;
                }
                catch (FontFormatException)
                {
                    return true;
                }
            },
            iter: FuzzCounts.Iterations * (1 + 1 + 1));

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies an index keeps the four numbers it is made of and is compared by them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyNumbers_AreKeptAndComparedByValue()
    {
        var cases = new CaseCount();
        Gen.Select(FuzzValues.Int, FuzzValues.Int, FuzzValues.Int, FuzzValues.Int).Sample(
            (count, size, start, origin) =>
            {
                _ = cases.Add();
                var index = new CffIndex(count, size, start, origin);
                var copy = new CffIndex(count, size, start, origin);
                return index.Count == count && index.OffsetSize == size && index.OffsetsStart == start && index.DataBase == origin
                    && index == copy && index.GetHashCode() == copy.GetHashCode() && index != index with { Count = count + 1 };
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
