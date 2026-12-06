// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks when a surface size is empty.</summary>
public sealed class SurfaceSizeTests
{
    /// <summary>Verifies that a size with no width or no height is empty and any other is not.</summary>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="empty">Whether the size is empty.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0, 5, true)]
    [Arguments(5, 0, true)]
    [Arguments(-1, 5, true)]
    [Arguments(5, -1, true)]
    [Arguments(5, 5, false)]
    public async Task IsEmpty_NeedsAWidthAndAHeight(int width, int height, bool empty) =>
        await Assert.That(new SurfaceSize(width, height).IsEmpty).IsEqualTo(empty);
}
