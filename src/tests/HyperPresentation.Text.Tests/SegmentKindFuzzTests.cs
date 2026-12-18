// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives segment kinds any script, direction and orientation.</summary>
public sealed class SegmentKindFuzzTests
{
    /// <summary>Verifies a kind keeps its script, direction and orientation and is compared by all three.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyParts_AreKeptAndComparedByValue()
    {
        var cases = new CaseCount();
        Gen.Select(EnumValues.CodePoints, Gen.Bool, Gen.Bool).Sample(
            (codePoint, rightToLeft, vertical) =>
            {
                _ = cases.Add();
                var script = UnicodeScripts.Of(codePoint);
                var kind = new SegmentKind(script, rightToLeft, vertical);
                var copy = new SegmentKind(script, rightToLeft, vertical);
                var (deconstructedScript, deconstructedDirection, deconstructedVertical) = kind;
                return ReferenceEquals(kind.Script, script) && kind.RightToLeft == rightToLeft && kind.Vertical == vertical
                    && ReferenceEquals(deconstructedScript, script) && deconstructedDirection == rightToLeft && deconstructedVertical == vertical
                    && kind == copy && kind.GetHashCode() == copy.GetHashCode()
                    && kind != kind with { RightToLeft = !rightToLeft } && kind != kind with { Vertical = !vertical };
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
