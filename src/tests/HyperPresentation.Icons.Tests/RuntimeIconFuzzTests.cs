// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks that an icon loaded while the program runs keeps what it is given, takes the usual kind, tint and sizes when it is given none, and is equal exactly when all of it is.</summary>
public sealed class RuntimeIconFuzzTests
{
    /// <summary>The most bytes of a source generated.</summary>
    private const int MostBytes = 8;

    /// <summary>Fuzzes the full constructor: the icon holds what was given and deconstructs to it.</summary>
    [Test]
    [Category("Fuzz")]
    public void New_AnyParts_AreKeptAndDeconstructed() =>
        Gen.Select(Gen.String, Gen.Byte.Array[0, MostBytes], Gen.String, Gen.String, Gen.String).Sample(
            static (name, bytes, kind, tint, sizes) =>
            {
                var icon = new RuntimeIcon(name, bytes, kind, tint, sizes);
                var (deconstructedName, deconstructedSource, deconstructedKind, deconstructedTint, deconstructedSizes) = icon;
                if (icon.Name != name || !icon.Source.Span.SequenceEqual(bytes) || icon.Kind != kind || icon.Tint != tint || icon.Sizes != sizes
                    || deconstructedName != name || !deconstructedSource.Span.SequenceEqual(bytes) || deconstructedKind != kind || deconstructedTint != tint || deconstructedSizes != sizes)
                {
                    throw new InvalidOperationException("The icon changed what it was given.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes the short constructor: it keeps the name and the bytes and leaves the kind, the tint and the sizes empty, so the source decides them.</summary>
    [Test]
    [Category("Fuzz")]
    public void New_NameAndBytesOnly_LeavesKindTintAndSizesEmpty() =>
        Gen.Select(Gen.String, Gen.Byte.Array[0, MostBytes]).Sample(
            static (name, bytes) =>
            {
                var icon = new RuntimeIcon(name, bytes);
                if (icon.Name != name || !icon.Source.Span.SequenceEqual(bytes) || icon.Kind.Length + icon.Tint.Length + icon.Sizes.Length != 0)
                {
                    throw new InvalidOperationException("The short constructor did not leave the rest empty.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes equality: two icons are equal exactly when every part is, and equal icons have the same hash.</summary>
    [Test]
    [Category("Fuzz")]
    public void Equals_AnyTwoIcons_AreEqualExactlyWhenEveryPartIs() =>
        Gen.Select(Gen.String, Gen.Byte.Array[0, MostBytes], Gen.String, Gen.String, Gen.Byte.Array[0, MostBytes], Gen.String, Gen.Bool).Sample(
            static (name, bytes, kind, otherName, otherBytes, otherKind, copy) =>
            {
                var first = new RuntimeIcon(name, bytes, kind, string.Empty, string.Empty);
                var second = copy ? first with { } : new(otherName, otherBytes, otherKind, string.Empty, string.Empty);
                var expected = first.Name == second.Name && first.Source.Equals(second.Source) && first.Kind == second.Kind;
                if (first.Equals(second) != expected || (first == second) != expected || (first != second) == expected || (expected && first.GetHashCode() != second.GetHashCode()))
                {
                    throw new InvalidOperationException("Equality does not follow the parts.");
                }
            },
            iter: FuzzCounts.Iterations);
}
