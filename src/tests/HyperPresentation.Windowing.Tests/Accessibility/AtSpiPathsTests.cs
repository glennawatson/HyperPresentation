// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.Linux.Accessibility.AtSpi;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>Checks that element numbers and AT-SPI object paths turn into each other.</summary>
public sealed class AtSpiPathsTests
{
    /// <summary>The number the application element has in these tests.</summary>
    private const int RootId = 7;

    /// <summary>An element number.</summary>
    private const int SomeId = 12;

    /// <summary>Verifies the path of the root and of another element.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task For_GivesTheRootPathAndTheNumberedPath()
    {
        await Assert.That(AtSpiPaths.For(RootId, RootId)).IsEqualTo(AtSpiNames.RootPath);
        await Assert.That(AtSpiPaths.For(SomeId, RootId)).IsEqualTo("/org/a11y/atspi/accessible/12");
    }

    /// <summary>Verifies the numbers found in paths.</summary>
    /// <param name="path">The path.</param>
    /// <param name="expected">The element number, or -1 when the path names no element.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("/org/a11y/atspi/accessible/root", RootId)]
    [Arguments("/org/a11y/atspi/accessible/12", SomeId)]
    [Arguments("/org/a11y/atspi/accessible/0", 0)]
    [Arguments("/org/a11y/atspi/accessible", -1)]
    [Arguments("/org/a11y/atspi/accessible/", -1)]
    [Arguments("/org/a11y/atspi/accessible/abc", -1)]
    [Arguments("/org/a11y/atspi/accessible/-4", -1)]
    [Arguments("/somewhere/else/12", -1)]
    public async Task TryParse_FindsTheElementANumberedPathNames(string path, int expected)
    {
        var found = AtSpiPaths.TryParse(path, RootId, out var id);

        await Assert.That(found).IsEqualTo(expected >= 0);
        if (found)
        {
            await Assert.That(id).IsEqualTo(expected);
        }
    }
}
