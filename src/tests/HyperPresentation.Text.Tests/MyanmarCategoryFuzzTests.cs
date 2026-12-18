// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives the Myanmar categories every defined value, and the category lookup every code point.</summary>
public sealed class MyanmarCategoryFuzzTests
{
    /// <summary>Verifies every category is named and parses back, and the lookup of any code point gives a defined category.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyCategory_IsNamedAndAnyCodePointHasOne()
    {
        var cases = new CaseCount();
        Gen.Select(Gen.Enum<MyanmarCategory>(), EnumValues.CodePoints).Sample(
            (category, codePoint) =>
            {
                _ = cases.Add();
                return EnumValues.IsNamedAndParses(category) && EnumValues.IsDefined(MyanmarShaper.CategoryOf(codePoint));
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
