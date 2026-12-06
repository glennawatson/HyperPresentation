// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Checks that language codes become OpenType language system tags.</summary>
public sealed class OtLanguagesTests
{
    /// <summary>The two letter codes that have a tag, apart from Chinese.</summary>
    private static readonly string[] Listed =
    [
        "ar", "fa", "ur", "ps", "sd", "he", "yi", "hi", "mr", "ne", "bn", "pa", "gu", "or", "ta", "te", "kn", "ml", "tr", "ro", "ja", "ko", "vi", "th",
        "nl", "pl", "az", "lt", "lv", "sr", "bg", "ru", "uk", "el", "fr", "de", "es", "it", "pt", "sv", "fi", "da",
    ];

    /// <summary>Verifies the tag of each language code.</summary>
    /// <param name="language">The language code.</param>
    /// <param name="tag">The four character tag, or empty for no tag.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("ar", "ARA ")]
    [Arguments("fa", "FAR ")]
    [Arguments("ur", "URD ")]
    [Arguments("ps", "PAS ")]
    [Arguments("sd", "SND ")]
    [Arguments("he", "IWR ")]
    [Arguments("yi", "JII ")]
    [Arguments("hi", "HIN ")]
    [Arguments("mr", "MAR ")]
    [Arguments("ne", "NEP ")]
    [Arguments("bn", "BEN ")]
    [Arguments("pa", "PAN ")]
    [Arguments("gu", "GUJ ")]
    [Arguments("or", "ORI ")]
    [Arguments("ta", "TAM ")]
    [Arguments("te", "TEL ")]
    [Arguments("kn", "KAN ")]
    [Arguments("ml", "MAL ")]
    [Arguments("tr", "TRK ")]
    [Arguments("ro", "ROM ")]
    [Arguments("ja", "JAN ")]
    [Arguments("ko", "KOR ")]
    [Arguments("vi", "VIT ")]
    [Arguments("th", "THA ")]
    [Arguments("nl", "NLD ")]
    [Arguments("pl", "PLK ")]
    [Arguments("az", "AZE ")]
    [Arguments("lt", "LTH ")]
    [Arguments("lv", "LVI ")]
    [Arguments("sr", "SRB ")]
    [Arguments("bg", "BGR ")]
    [Arguments("ru", "RUS ")]
    [Arguments("uk", "UKR ")]
    [Arguments("el", "ELL ")]
    [Arguments("fr", "FRA ")]
    [Arguments("de", "DEU ")]
    [Arguments("es", "ESP ")]
    [Arguments("it", "ITA ")]
    [Arguments("pt", "PTG ")]
    [Arguments("sv", "SVE ")]
    [Arguments("fi", "FIN ")]
    [Arguments("da", "DAN ")]
    [Arguments("TR", "TRK ")]
    [Arguments("tr-TR", "TRK ")]
    [Arguments("tr_TR", "TRK ")]
    [Arguments("zh", "ZHS ")]
    [Arguments("zh-Hans", "ZHS ")]
    [Arguments("zh-Hant", "ZHT ")]
    [Arguments("zh-TW", "ZHT ")]
    [Arguments("ZH-hk", "ZHH ")]
    [Arguments("xx", "")]
    [Arguments("english", "")]
    [Arguments("e", "")]
    [Arguments("", "")]
    public async Task TagFor_MapsLanguageCodes(string language, string tag) =>
        await Assert.That(OtLanguages.TagFor(language)).IsEqualTo(tag.Length == 0 ? 0U : OtTag.Of(tag));

    /// <summary>Verifies every two letter code: the ones in the table have a tag and all the others have none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TagFor_EveryTwoLetterCode_HasATagOnlyWhenListed()
    {
        var wrong = new List<string>();
        for (var first = 'a'; first <= 'z'; first++)
        {
            for (var second = 'a'; second <= 'z'; second++)
            {
                var code = new string([first, second]);
                var listed = Array.IndexOf(Listed, code) >= 0 || code == "zh";
                if ((OtLanguages.TagFor(code) != 0) != listed)
                {
                    wrong.Add(code);
                }
            }
        }

        await Assert.That(wrong).IsEmpty();
    }

    /// <summary>Verifies that no language gives no tag.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TagFor_Null_IsZero() => await Assert.That(OtLanguages.TagFor(null)).IsEqualTo(0U);
}
