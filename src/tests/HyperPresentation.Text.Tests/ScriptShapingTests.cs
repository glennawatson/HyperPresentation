// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Checks that text is shaped with the layout tables of the bundled fonts, script by script, and with the shaping options.</summary>
public sealed class ScriptShapingTests
{
    /// <summary>Latin text with a ligature pair, a kerning pair and a double f.</summary>
    private const string Latin = "fi AV office";

    /// <summary>The number of letters of the text "abc".</summary>
    private const int ThreeLetters = 3;

    /// <summary>Verifies that text in each script shapes to glyphs that belong to its characters.</summary>
    /// <param name="text">The text.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("क्षि कर्म स्त्री प्र द्य क़ कं क्\u200dष क्\u200cष कॉ कौ")]
    [Arguments("ক্ষ কি র্ক কো কৌ ক্ম")]
    [Arguments("ਕਿ ਪ੍ਰ ਕੈ ਕੋ ਂ")]
    [Arguments("ક્ષ કિ ર્ક કો")]
    [Arguments("କ୍ଷ କି ର୍କ କୋ କୈ")]
    [Arguments("கொ கோ கௌ க்ஷ கி")]
    [Arguments("క్ష కి ర్క కో")]
    [Arguments("ಕ್ಷ ಕಿ ರ್ಕ ಕೊ ಕೋ ಕೌ")]
    [Arguments("ക്ഷ കൊ കോ കൗ ര്ക")]
    [Arguments("ក្ក កើ ស្រ្ត ខ្មែរ ភាសាខ្មែរ កោ កៅ កុំ ក្រ")]
    [Arguments("မြန်မာ ကျွန် င်္က ကြီး မြေ ဖျော် ကျ ကြ")]
    [Arguments("ක්\u200dෂ කෙ කො කෝ කෞ ක්\u200dරි")]
    [Arguments("བྱ བྲ ཀྵ ཧྥ")]
    [Arguments("ᠮᠣᠩᠭᠣᠯ ᠬᠡᠯᠡ ᠠ ᠪ")]
    [Arguments("กำ น้ำ ก้า สวัสดี")]
    [Arguments("ກຳ ສະບາຍດີ")]
    [Arguments("გამარჯობა")]
    [Arguments("ሰላም")]
    [Arguments("Բարեւ")]
    public async Task Shape_BundledScripts_ProducesGlyphs(string text)
    {
        var face = new BundledScriptFonts().OpenFor(text.Replace("\u200d", string.Empty, StringComparison.Ordinal).Replace("\u200c", string.Empty, StringComparison.Ordinal));
        await Assert.That(face).IsNotNull();

        var glyphs = new List<ShapedGlyph>();
        var shaper = new OpenTypeShaper(new ShapingFont(face!.Program));
        _ = shaper.Shape(text, ShapingOptions.Default, glyphs);
        var again = new List<ShapedGlyph>();
        _ = shaper.Shape(text, ShapingOptions.Default, again);

        await Assert.That(glyphs.Count).IsGreaterThan(0);
        await Assert.That(glyphs.TrueForAll(glyph => glyph.Cluster >= 0 && glyph.Cluster < text.Length)).IsTrue();
        await Assert.That(glyphs.Sum(static glyph => glyph.Advance)).IsGreaterThan(0F);
        await Assert.That(again).IsEquivalentTo(glyphs);
    }

    /// <summary>Verifies that text in a script the Latin faces do not carry still shapes, with joining, mirroring and direction.</summary>
    /// <param name="text">The text.</param>
    /// <param name="direction">The direction option.</param>
    /// <param name="rightToLeft">Whether the text should resolve to a right to left base.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("مرحبا بالعالم (ب)", "Auto", true)]
    [Arguments("abc אבג 123 (ד)", "Auto", false)]
    [Arguments("אבג abc", "Auto", true)]
    [Arguments("abc", "RightToLeft", true)]
    [Arguments("אבג", "LeftToRight", false)]
    [Arguments("ـب ـبـ بـ لا لله", "RightToLeft", true)]
    [Arguments("abc \u202bאבג\u202c def", "Auto", false)]
    [Arguments("a1١٢b", "Auto", false)]
    public async Task Shape_Directions_ResolveTheBase(string text, string direction, bool rightToLeft)
    {
        var face = new BundledFaces().Get(TextFamily.Sans, false, false)!;
        var glyphs = new List<ShapedGlyph>();
        var options = ShapingOptions.Default with { Direction = Enum.Parse<TextDirection>(direction) };

        var resolved = new OpenTypeShaper(new ShapingFont(face.Program)).Shape(text, options, glyphs);

        await Assert.That(resolved).IsEqualTo(rightToLeft);
        await Assert.That(glyphs.Count).IsGreaterThan(0);
    }

    /// <summary>Verifies the shaping options: language, script, features, vertical writing and empty text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Shape_Options_AreApplied()
    {
        var face = new BundledFaces().Get(TextFamily.Sans, false, false)!;
        var shaper = new OpenTypeShaper(new ShapingFont(face.Program));
        var plain = Shape(shaper, Latin, ShapingOptions.Default);
        var withoutKerning = Shape(shaper, Latin, ShapingOptions.Default with { Features = [FontFeature.Off("kern"), FontFeature.Off("liga")] });
        var turkish = ShapingOptions.Default with { Language = "tr-TR", Script = "Latn" };
        var withFeatures = Shape(shaper, Latin, turkish with { Features = [FontFeature.On("smcp"), FontFeature.On("kern"), FontFeature.On("liga")] });
        var vertical = Shape(shaper, "ab、。ー", new(WritingMode.Vertical));
        var named = Shape(shaper, "abc", ShapingOptions.Default with { Script = "Grek", Language = "zh-Hant" });

        await Assert.That(plain.Count).IsGreaterThan(0);
        await Assert.That(withoutKerning.Count).IsGreaterThanOrEqualTo(plain.Count);
        await Assert.That(withFeatures.Count).IsGreaterThan(0);
        await Assert.That(vertical.Count).IsGreaterThan(0);
        await Assert.That(vertical.TrueForAll(static glyph => glyph.OffsetX == 0F)).IsTrue();
        await Assert.That(named.Count).IsEqualTo(ThreeLetters);
        await Assert.That(shaper.Shape(string.Empty, ShapingOptions.Default, plain)).IsFalse();
    }

    /// <summary>Verifies that Devanagari shapes with feature overrides, a language and a script name.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Shape_IndicWithOverrides_Shapes()
    {
        const string text = "क्षि कर्म";
        var face = new BundledScriptFonts().OpenFor(text)!;
        var shaper = new OpenTypeShaper(new ShapingFont(face.Program));
        FontFeature[] features = [FontFeature.Off("half"), FontFeature.Off("kern"), FontFeature.On("dist"), FontFeature.On("ss01")];
        var options = ShapingOptions.Default with { Language = "hi", Script = "Deva", Features = features };

        await Assert.That(Shape(shaper, text, options).Count).IsGreaterThan(0);
        await Assert.That(Shape(shaper, text, new(WritingMode.Vertical)).Count).IsGreaterThan(0);
    }

    /// <summary>Shapes a text.</summary>
    /// <param name="shaper">The shaper.</param>
    /// <param name="text">The text.</param>
    /// <param name="options">The options.</param>
    /// <returns>The glyphs.</returns>
    private static List<ShapedGlyph> Shape(OpenTypeShaper shaper, string text, ShapingOptions options)
    {
        var glyphs = new List<ShapedGlyph>();
        _ = shaper.Shape(text, options, glyphs);
        return glyphs;
    }
}
