// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks that what a layout declares and uses of icons keeps what it is given and is equal exactly when the items are.</summary>
public sealed class LayoutIconsFuzzTests
{
    /// <summary>The most declarations or uses generated for a layout.</summary>
    private const int MostItems = 4;

    /// <summary>Gets declarations of any name and file.</summary>
    private static Gen<IconDeclaration> Declarations { get; } =
        Gen.Select(Gen.String, Gen.String, Gen.Int, static (name, file, start) => new IconDeclaration(name, file, string.Empty, string.Empty, string.Empty, start, 0));

    /// <summary>Gets uses of any name.</summary>
    private static Gen<IconUse> Uses { get; } = Gen.Select(Gen.String, Gen.Int, static (name, start) => new IconUse(name, start, 0));

    /// <summary>Gets what layouts declare and use.</summary>
    private static Gen<LayoutIcons> Layouts { get; } = Gen.Select(
        Gen.String,
        Gen.String,
        Declarations.Array[0, MostItems],
        Uses.Array[0, MostItems],
        static (path, screen, declared, used) => new LayoutIcons(path, screen, new(declared), new(used)));

    /// <summary>Fuzzes construction: the layout holds what was given, in order.</summary>
    [Test]
    [Category("Fuzz")]
    public void New_AnyParts_AreKeptInOrder() =>
        Gen.Select(Gen.String, Gen.String, Declarations.Array[0, MostItems], Uses.Array[0, MostItems]).Sample(
            static (path, screen, declared, used) =>
            {
                var icons = new LayoutIcons(path, screen, new(declared), new(used));
                if (icons.Path != path || icons.Screen != screen || !icons.Declared.SequenceEqual(declared) || !icons.Used.SequenceEqual(used))
                {
                    throw new InvalidOperationException("The layout did not keep what it was given.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes equality: two layouts are equal exactly when the paths, the screens and the items are, and equal layouts have the same hash.</summary>
    [Test]
    [Category("Fuzz")]
    public void Equals_AnyTwoLayouts_AreEqualExactlyWhenEveryPartIs() =>
        Gen.Select(Layouts, Layouts, Gen.Bool).Sample(
            static (first, second, copy) =>
            {
                var other = copy ? first with { } : second;
                var expected = first.Path == other.Path && first.Screen == other.Screen && first.Declared.SequenceEqual(other.Declared) && first.Used.SequenceEqual(other.Used);
                if (first.Equals(other) != expected || (first == other) != expected || (first != other) == expected || (expected && first.GetHashCode() != other.GetHashCode()))
                {
                    throw new InvalidOperationException("Equality does not follow the parts.");
                }
            },
            iter: FuzzCounts.Iterations);
}
