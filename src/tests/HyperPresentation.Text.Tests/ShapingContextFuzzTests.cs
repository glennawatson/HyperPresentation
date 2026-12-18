// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives the shaping context any font and layout, and checks it keeps them by reference and is equal to a copy.</summary>
public sealed class ShapingContextFuzzTests
{
    /// <summary>Verifies the context keeps the very font and layout it was given, deconstructs to them, and is equal to a copy but not to a context of another font.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyFontAndLayout_AreKeptByReference()
    {
        var cases = new CaseCount();
        EnumValues.CodePoints.Sample(
            codePoint =>
            {
                _ = cases.Add();
                var font = new ShapingFont(TestFonts.Open(TestFonts.WithCharacter(codePoint)));
                var other = new ShapingFont(TestFonts.Open(TestFonts.WithCharacter(codePoint)));
                var layout = new OtFontLayout(font);
                var context = new ShapingContext(font, layout);
                var (source, held) = context;
                return ReferenceEquals(context.Source, font) && ReferenceEquals(context.Layout, layout) && ReferenceEquals(source, font) && ReferenceEquals(held, layout)
                    && context == new ShapingContext(font, layout) && context != context with { Source = other };
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
