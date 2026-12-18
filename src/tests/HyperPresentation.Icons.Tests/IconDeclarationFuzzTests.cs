// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks that a declaration keeps what it is given, is equal exactly when all of it is, and gives the declaration an end point bakes.</summary>
public sealed class IconDeclarationFuzzTests
{
    /// <summary>The most changes generated for a declaration.</summary>
    private const int MostChanges = 4;

    /// <summary>Gets changes for a few end points, with some parts empty so they leave the icon's as they are.</summary>
    private static Gen<PlatformIcon> Changes { get; } = Gen.Select(
        Gen.OneOf("Linux", "windows", "MacOS", "Other"),
        Gen.OneOf(string.Empty, "own.svg", "own.png"),
        Gen.OneOf(string.Empty, "svg", "bitmap"),
        Gen.OneOf(string.Empty, "true", "false"),
        Gen.OneOf(string.Empty, "16", "16,32"),
        static (endPoint, file, kind, tint, sizes) => new PlatformIcon(endPoint, file, kind, tint, sizes));

    /// <summary>Fuzzes the short constructor: it holds what was given and no end point changes anything.</summary>
    [Test]
    [Category("Fuzz")]
    public void New_WithoutChanges_KeepsThePartsAndIsTheSameForEveryEndPoint() =>
        Gen.Select(Gen.String, Gen.String, Gen.String, Gen.String, Gen.String, Gen.Int, Gen.Int, Gen.String).Sample(
            static (name, file, kind, tint, sizes, start, length, endPoint) =>
            {
                var declaration = new IconDeclaration(name, file, kind, tint, sizes, start, length);
                if (declaration.Name != name || declaration.File != file || declaration.Kind != kind || declaration.Tint != tint || declaration.Sizes != sizes
                    || declaration.Start != start || declaration.Length != length || declaration.Platforms.Length != 0 || declaration.For(endPoint) != declaration)
                {
                    throw new InvalidOperationException("The declaration changed what it was given, or an end point changed it.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes the declaration an end point bakes: it is the icon's with each matching change applied in order, and every other part stays.</summary>
    [Test]
    [Category("Fuzz")]
    public void For_AnyChanges_AppliesEachMatchingChangeInOrder() =>
        Gen.Select(Changes.Array[0, MostChanges], Gen.OneOf("linux", "WINDOWS", "macos", "Other", "none")).Sample(
            static (changes, endPoint) =>
            {
                var declaration = new IconDeclaration("name", "base.svg", "svg", "true", "16", 1, MostChanges, new(changes));
                var expected = declaration;
                foreach (var change in changes)
                {
                    if (string.Equals(change.EndPoint, endPoint, StringComparison.OrdinalIgnoreCase))
                    {
                        expected = expected with
                        {
                            File = change.File.Length == 0 ? expected.File : change.File,
                            Kind = change.Kind.Length == 0 ? expected.Kind : change.Kind,
                            Tint = change.Tint.Length == 0 ? expected.Tint : change.Tint,
                            Sizes = change.Sizes.Length == 0 ? expected.Sizes : change.Sizes,
                        };
                    }
                }

                if (declaration.For(endPoint) != expected)
                {
                    throw new InvalidOperationException($"The declaration for {endPoint} is not the one the changes give.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes equality: two declarations are equal exactly when every part and every change is, and equal declarations have the same hash.</summary>
    [Test]
    [Category("Fuzz")]
    public void Equals_AnyTwoDeclarations_AreEqualExactlyWhenEveryPartIs() =>
        Gen.Select(Gen.String, Gen.String, Changes.Array[0, MostChanges], Gen.String, Gen.String, Changes.Array[0, MostChanges], Gen.Bool).Sample(
            static (name, file, changes, otherName, otherFile, otherChanges, copy) =>
            {
                var first = new IconDeclaration(name, file, string.Empty, string.Empty, string.Empty, 0, 0, new(changes));
                var second = copy ? first with { } : new(otherName, otherFile, string.Empty, string.Empty, string.Empty, 0, 0, new(otherChanges));
                var expected = first.Name == second.Name && first.File == second.File && first.Platforms.SequenceEqual(second.Platforms);
                if (first.Equals(second) != expected || (first == second) != expected || (first != second) == expected || (expected && first.GetHashCode() != second.GetHashCode()))
                {
                    throw new InvalidOperationException("Equality does not follow the parts.");
                }
            },
            iter: FuzzCounts.Iterations);
}
