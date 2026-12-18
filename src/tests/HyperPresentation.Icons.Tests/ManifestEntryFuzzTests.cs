// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks that an entry of a manifest keeps what it is given and is equal exactly when all of it is.</summary>
public sealed class ManifestEntryFuzzTests
{
    /// <summary>Gets entries of any name, file, result and text.</summary>
    private static Gen<ManifestEntry> Entries { get; } =
        Gen.Select(Gen.String, Gen.String, Gen.Enum<BakeStatus>(), Gen.String, static (name, file, status, text) => new ManifestEntry(name, file, status, text));

    /// <summary>Fuzzes construction: the entry holds what was given and deconstructs to it.</summary>
    [Test]
    [Category("Fuzz")]
    public void New_AnyParts_AreKeptAndDeconstructed() =>
        Gen.Select(Gen.String, Gen.String, Gen.Enum<BakeStatus>(), Gen.String).Sample(
            static (name, file, status, text) =>
            {
                var entry = new ManifestEntry(name, file, status, text);
                var (deconstructedName, deconstructedFile, deconstructedStatus, deconstructedText) = entry;
                if (entry.Name != name || entry.File != file || entry.Status != status || entry.Text != text
                    || deconstructedName != name || deconstructedFile != file || deconstructedStatus != status || deconstructedText != text)
                {
                    throw new InvalidOperationException("The entry changed what it was given.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes equality: two entries are equal exactly when every part is, and equal entries have the same hash.</summary>
    [Test]
    [Category("Fuzz")]
    public void Equals_AnyTwoEntries_AreEqualExactlyWhenEveryPartIs() =>
        Gen.Select(Entries, Entries, Gen.Bool).Sample(
            static (first, second, copy) =>
            {
                var other = copy ? first with { } : second;
                var expected = first.Name == other.Name && first.File == other.File && first.Status == other.Status && first.Text == other.Text;
                if (first.Equals(other) != expected || (first == other) != expected || (first != other) == expected || (expected && first.GetHashCode() != other.GetHashCode()))
                {
                    throw new InvalidOperationException("Equality does not follow the parts.");
                }
            },
            iter: FuzzCounts.Iterations);
}
