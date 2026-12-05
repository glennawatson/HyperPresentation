// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperUI.Controls.Painting;
using HyperUI.Controls.Shapes;
using HyperUI.Controls.Theming;

namespace HyperUI.Controls.Tests;

/// <summary>Makes looks for tests: the soft light scheme at a scale of one with block text.</summary>
internal static class TestLook
{
    /// <summary>Makes a look that draws into a frame's backend.</summary>
    /// <param name="shapes">The frame's shape cache.</param>
    /// <returns>The look.</returns>
    internal static ControlLook For(ShapeCache shapes) => new(SoftPalettes.Light, ControlMetrics.Default, shapes, new BlockTextPainter());
}
