// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Numerics;
using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Checks the feature masks are single, separate bits, so a glyph can be in any set of them.</summary>
public sealed class ShapeMasksFuzzTests
{
    /// <summary>Verifies each mask is one bit, no two masks share it, and any set of masks added together keeps each one apart.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyMasks_AreSeparateSingleBits()
    {
        var cases = new CaseCount();
        uint[] masks =
        [
            ShapeMasks.Global, ShapeMasks.Isolated, ShapeMasks.Final, ShapeMasks.Medial, ShapeMasks.Initial, ShapeMasks.Reph,
            ShapeMasks.PreBase, ShapeMasks.Pref, ShapeMasks.Blwf, ShapeMasks.Abvf, ShapeMasks.Pstf, ShapeMasks.Cfar,
        ];
        Gen.Bool.Array[masks.Length].Sample(
            chosen =>
            {
                _ = cases.Add();
                uint combined = 0;
                var count = 0;
                for (var i = 0; i < masks.Length; i++)
                {
                    if (!chosen[i])
                    {
                        continue;
                    }

                    combined |= masks[i];
                    count++;
                }

                return Array.TrueForAll(masks, BitOperations.IsPow2) && BitOperations.PopCount(combined) == count && ShapeMasks.Global == 1;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
