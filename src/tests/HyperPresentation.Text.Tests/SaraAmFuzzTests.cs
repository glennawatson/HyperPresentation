// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives the sara am split any number, and the two signs the standard splits every time.</summary>
public sealed class SaraAmFuzzTests
{
    /// <summary>The Thai sara am.</summary>
    private const int ThaiSaraAm = 0x0E33;

    /// <summary>The Lao am.</summary>
    private const int LaoAm = 0x0EB3;

    /// <summary>Verifies only the Thai and Lao am split, into the nikhahit or niggahita and the long a, and every other number gives nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyNumber_SplitsOnlyIfItIsAnAm()
    {
        var cases = new CaseCount();
        Gen.Frequency((FuzzCounts.Common, EnumValues.CodePoints), (FuzzCounts.Common, Gen.Int[ThaiSaraAm - 1, LaoAm + 1]), (FuzzCounts.Rare, EnumValues.NotCodePoints)).Sample(
            number =>
            {
                _ = cases.Add();
                var split = SaraAm.TrySplit(number, out var mark, out var vowel);
                return number switch
                {
                    ThaiSaraAm => split && mark == 0x0E4D && vowel == 0x0E32,
                    LaoAm => split && mark == 0x0ECD && vowel == 0x0EB2,
                    _ => !split && mark == 0 && vowel == 0,
                };
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
