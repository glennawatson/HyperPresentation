// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

extern alias EndPointGenerator;

using CsCheck;
using Reader = EndPointGenerator::HyperPresentation.Icons.LayoutIconReader;
using Scan = EndPointGenerator::HyperPresentation.Icons.Generator.LayoutScan;
using Scanner = EndPointGenerator::HyperPresentation.Icons.Generator.IconScanner;
using Spot = EndPointGenerator::HyperPresentation.Icons.Generator.Place;
using TheIcons = EndPointGenerator::HyperPresentation.Icons.LayoutIcons;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks that what a scan of a layout finds keeps its parts and is equal exactly when all of them are, and that the scanner agrees with the layout reader for any text.</summary>
public sealed class LayoutScanFuzzTests
{
    /// <summary>The path of the layout.</summary>
    private const string Path = "/project/Hub.ui.json";

    /// <summary>The most places generated.</summary>
    private const int MostPlaces = 3;

    /// <summary>The most characters of a generated text.</summary>
    private const int MostText = 60;

    /// <summary>Gets places of any start.</summary>
    private static Gen<Spot> Places { get; } = Gen.Select(Gen.Int, static start => new Spot(Path, start, 0, 0, 0, 0, 0));

    /// <summary>Gets the icons of a layout, with no declarations and no uses.</summary>
    private static Gen<TheIcons> Icons { get; } = Gen.Select(Gen.String, Gen.String, static (path, screen) => new TheIcons(path, screen, default, default));

    /// <summary>Fuzzes construction: the scan holds what was given and deconstructs to it.</summary>
    [Test]
    [Category("Fuzz")]
    public void New_AnyParts_AreKeptAndDeconstructed() =>
        Gen.Select(Icons, Places.Array[0, MostPlaces], Places.Array[0, MostPlaces]).Sample(
            static (icons, declaredAt, usedAt) =>
            {
                var scan = new Scan(icons, new(declaredAt), new(usedAt));
                var (deconstructedIcons, _, _) = scan;
                if (scan.Icons != icons || !scan.DeclaredAt.SequenceEqual(declaredAt) || !scan.UsedAt.SequenceEqual(usedAt) || deconstructedIcons != icons)
                {
                    throw new InvalidOperationException("The scan changed what it was given.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes equality: two scans are equal exactly when the icons and every place are, and equal scans have the same hash.</summary>
    [Test]
    [Category("Fuzz")]
    public void Equals_AnyTwoScans_AreEqualExactlyWhenEveryPartIs() =>
        Gen.Select(Icons, Places.Array[0, MostPlaces], Icons, Places.Array[0, MostPlaces], Gen.Bool).Sample(
            static (icons, places, otherIcons, otherPlaces, copy) =>
            {
                var first = new Scan(icons, new(places), default);
                var second = copy ? first with { } : new(otherIcons, new(otherPlaces), default);
                var expected = first.Icons == second.Icons && first.DeclaredAt.SequenceEqual(second.DeclaredAt);
                if (first.Equals(second) != expected || (first == second) != expected || (first != second) == expected || (expected && first.GetHashCode() != second.GetHashCode()))
                {
                    throw new InvalidOperationException("Equality does not follow the parts.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes the scanner: for any text it finds nothing exactly when the layout reader finds no icon, and otherwise has a place for each declaration and use.</summary>
    [Test]
    [Category("Fuzz")]
    public void Scan_AnyText_AgreesWithTheLayoutReader() =>
        Gen.Select(Gen.String[0, MostText], Gen.Bool).Sample(
            static (noise, valid) =>
            {
                var members = noise.Replace("\"", string.Empty, StringComparison.Ordinal).Replace("\\", string.Empty, StringComparison.Ordinal);
                var text = valid ? IconSamples.Hub(IconSamples.Mark, IconSamples.MarkFile, members) : noise;
                var read = Reader.Read(Path, text);
                var scan = Scanner.Scan(Path, text);
                var expectedNull = read is null || (read.Declared.Length == 0 && read.Used.Length == 0);
                if ((scan is null) != expectedNull || (scan is not null && (scan.DeclaredAt.Length != scan.Icons.Declared.Length || scan.UsedAt.Length != scan.Icons.Used.Length)))
                {
                    throw new InvalidOperationException($"The scanner and the reader disagree about \"{text}\".");
                }
            },
            iter: FuzzCounts.Iterations);
}
