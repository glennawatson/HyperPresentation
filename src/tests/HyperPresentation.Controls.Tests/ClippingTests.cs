// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks how a nested part's box is cut to the clip in force.</summary>
public sealed class ClippingTests
{
    /// <summary>A box's side.</summary>
    private const int Side = 100;

    /// <summary>Verifies that a box is cut to a clip in force and kept whole when none is.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Within_CutsToTheClipInForceOnly()
    {
        var box = new LayoutRect(0, 0, Side, Side);
        var clip = box with { X = Side >> 1 };
        var expected = clip with { Width = Side >> 1 };

        await Assert.That(Clipping.Within(box, default)).IsEqualTo(box);
        await Assert.That(Clipping.Within(box, clip)).IsEqualTo(expected);
    }
}
