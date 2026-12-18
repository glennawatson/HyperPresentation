// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;

namespace HyperPresentation.Text.Tests;

/// <summary>Asks the lookup of bundled font files for every name it has, for any other text, and for texts that hash the same as a name but are not it.</summary>
public sealed class BundledFontFilesFuzzTests
{
    /// <summary>Verifies every bundled name is found, and a string that hashes the same as a name but differs from it is not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EveryName_IsFound_AndItsHashCollisionIsNot()
    {
        foreach (var name in BundledFontFiles.Names)
        {
            var collision = StringHashCollisions.Of(name);

            using (Assert.Multiple())
            {
                await Assert.That(collision).IsNotEqualTo(name);
                await Assert.That(StringHashCollisions.Hash(collision)).IsEqualTo(StringHashCollisions.Hash(name));
                await Assert.That(BundledFontFiles.Find(name).IsEmpty).IsFalse().Because(name);
                await Assert.That(BundledFontFiles.Find(collision).IsEmpty).IsTrue().Because(name);
            }
        }
    }

    /// <summary>Verifies any text that is not a bundled name finds nothing, and a text that is one finds a file.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyText_IsFoundOnlyIfItIsABundledName()
    {
        var cases = new CaseCount();
        var names = BundledFontFiles.Names;
        Gen.Select(FuzzNumbers.Word, Gen.Int[0, names.Length - 1], Gen.Int[0, names.Length]).Sample(
            (word, pick, cut) =>
            {
                _ = cases.Add();
                var truncated = names[pick][..Math.Min(cut, names[pick].Length - 1)];
                return (BundledFontFiles.Find(word).IsEmpty == (Array.IndexOf(names, word) < 0))
                    && (!BundledFontFiles.Find(truncated).IsEmpty == (Array.IndexOf(names, truncated) >= 0))
                    && !BundledFontFiles.Find(names[pick]).IsEmpty;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
