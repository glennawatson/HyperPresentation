// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives the shaping kinds every defined value, and the script lookup every code point.</summary>
public sealed class ShapingKindFuzzTests
{
    /// <summary>Verifies every kind is named and parses back, and the script of any code point has a defined kind.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyKind_IsNamedAndAnyCodePointHasOne()
    {
        var cases = new CaseCount();
        Gen.Select(Gen.Enum<ShapingKind>(), EnumValues.CodePoints).Sample(
            (kind, codePoint) =>
            {
                _ = cases.Add();
                return EnumValues.IsNamedAndParses(kind) && EnumValues.IsDefined(UnicodeScripts.Of(codePoint).Kind);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
