// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives the language tag lookup any text, and language tags written the ways the standard allows.</summary>
public sealed class OtLanguagesFuzzTests
{
    /// <summary>Verifies the languages the table names give their tag in any letter case and with any region after a dash or an underscore.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyKnownLanguage_GivesItsTagWhateverTheCaseAndRegion()
    {
        var cases = new CaseCount();
        string[] languages = ["ar", "fa", "he", "hi", "ta", "tr", "ja", "ko", "th", "ru", "fr", "de", "es"];
        string[] tags = ["ARA ", "FAR ", "IWR ", "HIN ", "TAM ", "TRK ", "JAN ", "KOR ", "THA ", "RUS ", "FRA ", "DEU ", "ESP "];
        Gen.Select(Gen.Int[0, languages.Length - 1], Gen.Bool, Gen.Bool, Gen.String["ABCDEFGHIJKLMNOPQRSTUVWXYZ"].Array[0, 2]).Sample(
            (pick, upper, underscore, regions) =>
            {
                _ = cases.Add();
                var language = upper ? languages[pick].ToUpperInvariant() : languages[pick];
                var written = regions.Length == 0 ? language : $"{language}{(underscore ? '_' : '-')}{string.Join(underscore ? '_' : '-', regions)}";
                return OtLanguages.TagFor(written) == OtTag.Of(tags[pick]);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies Chinese gets the traditional tag for a Hant script or a Taiwan region, the Hong Kong tag for that region, and the simplified tag otherwise.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Chinese_GetsATagFromItsScriptOrRegion()
    {
        var cases = new CaseCount();
        string[] subtags = ["Hant", "hant", "TW", "tw", "HK", "hk", "Hans", "CN", "SG", string.Empty];
        string[] expected = ["ZHT ", "ZHT ", "ZHT ", "ZHT ", "ZHH ", "ZHH ", "ZHS ", "ZHS ", "ZHS ", "ZHS "];
        Gen.Select(Gen.Int[0, subtags.Length - 1], Gen.Bool, Gen.Bool).Sample(
            (pick, upper, underscore) =>
            {
                _ = cases.Add();
                var written = subtags[pick].Length == 0 ? "zh" : $"{(upper ? "ZH" : "zh")}{(underscore ? '_' : '-')}{subtags[pick]}";
                return OtLanguages.TagFor(written) == OtTag.Of(expected[pick]);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies no text, text whose first part is not two letters, and a language the table lacks give zero.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnythingElse_GivesZero()
    {
        var cases = new CaseCount();
        Gen.Select(Gen.String[Gen.Char['a', 'z'], 3, 8], Gen.Const("qq"), Gen.Const("xx")).Sample(
            (longName, unknownTwo, unknownTwoAgain) =>
            {
                _ = cases.Add();
                return OtLanguages.TagFor(null) == 0 && OtLanguages.TagFor(string.Empty) == 0 && OtLanguages.TagFor(longName) == 0
                    && OtLanguages.TagFor($"{unknownTwo}-{longName}") == 0 && OtLanguages.TagFor(unknownTwoAgain) == 0 && OtLanguages.TagFor("a") == 0;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies any text is answered with a tag or zero, and with the same answer each time.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyText_IsAnsweredTheSameEachTime()
    {
        var cases = new CaseCount();
        Gen.String.Null().Sample(
            text =>
            {
                _ = cases.Add();
                return OtLanguages.TagFor(text) == OtLanguages.TagFor(text);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
