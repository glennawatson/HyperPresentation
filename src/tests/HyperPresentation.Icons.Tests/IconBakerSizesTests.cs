// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Icons;
using HyperPresentation.Controls.Theming;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks that the sizes an icon is baked at by default are the exact sizes the controls draw it at.</summary>
public sealed class IconBakerSizesTests
{
    /// <summary>Verifies that the default sizes include, for each common display scale, the exact side of an icon beside text and of a large icon.</summary>
    /// <param name="scale">The display scale.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(1.0)]
    [Arguments(1.25)]
    [Arguments(1.5)]
    [Arguments(1.75)]
    [Arguments(2.0)]
    [Arguments(2.5)]
    [Arguments(3.0)]
    public async Task DefaultSizes_ContainTheSideTheControlsDrawAt(double scale)
    {
        var side = ControlMetrics.For(scale).IconSize;

        await Assert.That(IconBaker.DefaultSizes()).Contains(side);
        await Assert.That(IconBaker.DefaultSizes()).Contains(side << 1);
    }

    /// <summary>Verifies that the default sizes rise, so the bake accepts them as they are.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DefaultSizes_RiseAndAreAccepted()
    {
        var sizes = IconBaker.DefaultSizes();

        await Assert.That(sizes.Order().SequenceEqual(sizes)).IsTrue();
        await Assert.That(sizes.Distinct().Count()).IsEqualTo(sizes.Length);
        await Assert.That(IconBaker.TrySizes(string.Empty, out var made, out var message)).IsTrue().Because(message);
        await Assert.That(made).IsEquivalentTo(sizes);
        await Assert.That(Array.TrueForAll(sizes, static size => size <= BakedLayout.MostSize)).IsTrue();
    }
}
