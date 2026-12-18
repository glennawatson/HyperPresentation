// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Icons;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks that the sizes an icon is baked at are read the way the declaration says, for any text, and that every bake of a declaration is refused or baked.</summary>
public sealed class IconBakerFuzzTests
{
    /// <summary>The smallest side an icon can be baked at.</summary>
    private const int LeastSize = 4;

    /// <summary>The most sizes a list generated has.</summary>
    private const int MostListed = 5;

    /// <summary>The largest number a size list generated holds, beyond what can be baked.</summary>
    private const int MostNumber = 1_500;

    /// <summary>The most bytes of a source generated.</summary>
    private const int MostBytes = 24;

    /// <summary>Gets the entries of a size list: usual numbers, ones out of range, and text that is no number.</summary>
    private static Gen<string> Entries { get; } = Gen.Frequency(
        (FuzzCounts.Common, Gen.Int[LeastSize, 64].Select(static size => size.ToString(System.Globalization.CultureInfo.InvariantCulture))),
        (FuzzCounts.Common, Gen.Int[-8, MostNumber].Select(static size => size.ToString(System.Globalization.CultureInfo.InvariantCulture))),
        (FuzzCounts.Rare, Gen.OneOf(string.Empty, " ", "x", "1.5", "99999999999")));

    /// <summary>Fuzzes the usual sizes: every call gives sizes that rise, lie in the range that can be baked, fit the levels, and are the caller's own array.</summary>
    [Test]
    [Category("Fuzz")]
    public void DefaultSizes_EveryCall_GivesRisingSizesInRangeInAnArrayOfItsOwn() =>
        Gen.Int[0, MostListed].Sample(
            static spoil =>
            {
                var first = IconBaker.DefaultSizes();
                var kept = (int[])first.Clone();
                var inRange = Array.TrueForAll(first, static size => size >= LeastSize && size <= BakedLayout.MostSize);
                var rising = first.Zip(first.Skip(1), static (before, after) => before < after).All(static ordered => ordered);
                Array.Fill(first, spoil);
                if (first.Length == 0 || first.Length > BakedLayout.MostLevels || !inRange || !rising || !IconBaker.DefaultSizes().SequenceEqual(kept))
                {
                    throw new InvalidOperationException("The usual sizes are not rising sizes in range, or the array is shared.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes reading the sizes: for any text the answer is valid exactly when a plain reading of the numbers finds each in range and none twice, and then the sizes rise.</summary>
    [Test]
    [Category("Fuzz")]
    public void TrySizes_AnyText_IsValidExactlyWhenEveryNumberIsInRangeAndNoneRepeats() =>
        Gen.Select(Entries.Array[0, MostListed], Gen.Bool).Sample(
            static (entries, blank) =>
            {
                var text = blank ? string.Empty : string.Join(',', entries);
                var parsed = text.Length == 0 ? IconBaker.DefaultSizes() : text.Split(',').Select(static part => int.TryParse(part, out var size) ? size : 0).ToArray();
                var expected = Array.TrueForAll(parsed, static size => size >= LeastSize && size <= BakedLayout.MostSize) && parsed.Distinct().Count() == parsed.Length
                    && parsed.Length <= BakedLayout.MostLevels;

                var valid = IconBaker.TrySizes(text, out var sizes, out var message);

                var rising = sizes.Zip(sizes.Skip(1), static (before, after) => before < after).All(static ordered => ordered);
                if (valid != expected || valid != (message.Length == 0) || !sizes.Order().SequenceEqual(sizes) || (valid && !rising))
                {
                    throw new InvalidOperationException($"\"{text}\" was read as {valid} with \"{message}\".");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes baking: any bytes under any declaration give a result that is baked with bytes or failed without, and a bake for no end point is refused.</summary>
    [Test]
    [Category("Fuzz")]
    public void Bake_AnyDeclaration_IsBakedWithBytesOrFailedWithout() =>
        Gen.Select(Gen.Byte.Array[0, MostBytes], Entries, Gen.OneOf(string.Empty, "svg", "bitmap", "other"), Gen.OneOf(string.Empty, "true", "false"), Gen.Enum<BakeTarget>()).Sample(
            static (bytes, size, kind, tint, target) =>
            {
                var declaration = new IconDeclaration("name", "file", kind, tint, size, 0, 0);

                var result = IconBaker.Bake(bytes, declaration, target, CancellationToken.None);

                var baked = result.Status == BakeStatus.Baked;
                var shouldFail = bytes.Length == 0 || target == BakeTarget.None || !IconBaker.TrySizes(size, out _, out _);
                if (baked == (result.Bytes.Length == 0) || (shouldFail && baked) || (!baked && result.Message.Length == 0) || (baked && result.Message.Length != 0))
                {
                    throw new InvalidOperationException($"The bake gave {result.Status} with {result.Bytes.Length} bytes and \"{result.Message}\".");
                }
            },
            iter: FuzzCounts.CostlyIterations);

    /// <summary>Fuzzes the refusal of no declaration: a missing declaration is the one thing refused with an exception.</summary>
    [Test]
    [Category("Fuzz")]
    public void Bake_NoDeclaration_IsRefusedWithTheDocumentedException() =>
        Gen.Select(Gen.Byte.Array[0, MostBytes], Gen.Enum<BakeTarget>()).Sample(
            static (bytes, target) =>
            {
                try
                {
                    _ = IconBaker.Bake(bytes, null!, target, CancellationToken.None);
                }
                catch (ArgumentNullException)
                {
                    return;
                }

                throw new InvalidOperationException("A missing declaration was not refused.");
            },
            iter: FuzzCounts.Iterations);
}
