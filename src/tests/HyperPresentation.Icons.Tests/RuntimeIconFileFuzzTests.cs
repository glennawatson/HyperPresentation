// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks that an icon file loaded while the program runs keeps what it is given, takes the usual kind, tint and sizes when given none, and is equal exactly when all of it is.</summary>
public sealed class RuntimeIconFileFuzzTests
{
    /// <summary>Fuzzes the full constructor: the icon holds what was given and deconstructs to it.</summary>
    [Test]
    [Category("Fuzz")]
    public void New_AnyParts_AreKeptAndDeconstructed() =>
        Gen.Select(Gen.String, Gen.String, Gen.String, Gen.String, Gen.String).Sample(
            static (name, path, kind, tint, sizes) =>
            {
                var icon = new RuntimeIconFile(name, path, kind, tint, sizes);
                var (deconstructedName, deconstructedPath, deconstructedKind, deconstructedTint, deconstructedSizes) = icon;
                if (icon.Name != name || icon.Path != path || icon.Kind != kind || icon.Tint != tint || icon.Sizes != sizes
                    || deconstructedName != name || deconstructedPath != path || deconstructedKind != kind || deconstructedTint != tint || deconstructedSizes != sizes)
                {
                    throw new InvalidOperationException("The icon changed what it was given.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes the short constructor: it keeps the name and the path and leaves the kind, the tint and the sizes empty, so the file decides them.</summary>
    [Test]
    [Category("Fuzz")]
    public void New_NameAndPathOnly_LeavesKindTintAndSizesEmpty() =>
        Gen.Select(Gen.String, Gen.String).Sample(
            static (name, path) =>
            {
                var icon = new RuntimeIconFile(name, path);
                if (icon.Name != name || icon.Path != path || icon.Kind.Length + icon.Tint.Length + icon.Sizes.Length != 0)
                {
                    throw new InvalidOperationException("The short constructor did not leave the rest empty.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes equality: two icons are equal exactly when every part is, and equal icons have the same hash.</summary>
    [Test]
    [Category("Fuzz")]
    public void Equals_AnyTwoIcons_AreEqualExactlyWhenEveryPartIs() =>
        Gen.Select(Gen.String, Gen.String, Gen.String, Gen.String, Gen.String, Gen.String, Gen.Bool).Sample(
            static (name, path, kind, otherName, otherPath, otherKind, copy) =>
            {
                var first = new RuntimeIconFile(name, path, kind, string.Empty, string.Empty);
                var second = copy ? first with { } : new(otherName, otherPath, otherKind, string.Empty, string.Empty);
                var expected = first.Name == second.Name && first.Path == second.Path && first.Kind == second.Kind;
                if (first.Equals(second) != expected || (first == second) != expected || (first != second) == expected || (expected && first.GetHashCode() != second.GetHashCode()))
                {
                    throw new InvalidOperationException("Equality does not follow the parts.");
                }
            },
            iter: FuzzCounts.Iterations);
}
