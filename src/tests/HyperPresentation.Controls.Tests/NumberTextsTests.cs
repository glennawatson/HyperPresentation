// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using CsCheck;
using HyperPresentation.Controls.Painting;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the kept number texts give the same string for a number kept and write any number correctly.</summary>
public sealed class NumberTextsTests
{
    /// <summary>A number larger than the runtime keeps one string for.</summary>
    private const int Large = 4_096;

    /// <summary>The numbers a test keeps.</summary>
    private const int Kept = 3;

    /// <summary>Checks a kept number gives the same string, and a full cache lets go of the number kept longest.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Of_KeepsTheTextUntilReplaced()
    {
        var texts = new NumberTexts(Kept);
        var first = texts.Of(Large);
        var again = texts.Of(Large);
        _ = texts.Of(Large + 1);
        _ = texts.Of(Large + 1 + 1);
        _ = texts.Of(Large + Kept);
        var replaced = texts.Of(Large);

        await Assert.That(again).IsSameReferenceAs(first);
        await Assert.That(replaced).IsNotSameReferenceAs(first);
        await Assert.That(replaced).IsEqualTo(Large.ToString(CultureInfo.CurrentCulture));
        await Assert.That(new NumberTexts(int.MaxValue).Capacity).IsLessThanOrEqualTo(Large);
        await Assert.That(new NumberTexts(-1).Capacity).IsEqualTo(1);
        await Assert.That(new NumberTexts(0).Of(0)).IsEqualTo("0");
    }

    /// <summary>Checks any numbers, in any order, are written as the current culture writes them.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyNumbers_AreWrittenCorrectly() =>
        Gen.Select(Gen.Int[1, Kept + Kept], Gen.Int.Array[0, Kept * Kept]).Sample(static (capacity, numbers) =>
        {
            var texts = new NumberTexts(capacity);
            return Array.TrueForAll(numbers, number => texts.Of(number) == number.ToString(CultureInfo.CurrentCulture));
        });
}
