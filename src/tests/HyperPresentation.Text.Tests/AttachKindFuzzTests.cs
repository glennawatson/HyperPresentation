// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives the attachment kinds every defined value, and a position every kind.</summary>
public sealed class AttachKindFuzzTests
{
    /// <summary>Verifies every kind is named and parses back, a glyph position keeps it, and a new position attaches to nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyKind_IsNamedAndKeptByAPosition()
    {
        var cases = new CaseCount();
        Gen.Enum<AttachKind>().Sample(
            kind =>
            {
                _ = cases.Add();
                var position = new GlyphPosition(0, 0, 0) { Attach = kind };
                return EnumValues.IsNamedAndParses(kind) && position.Attach == kind && new GlyphPosition(0, 0, 0).Attach == AttachKind.None;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
