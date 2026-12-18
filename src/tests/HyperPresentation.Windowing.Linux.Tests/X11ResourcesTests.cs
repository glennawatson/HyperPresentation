// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using HyperPresentation.Platform.Linux.X11;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Reads the dots per inch from the resource text a desktop keeps on the root window.</summary>
public sealed class X11ResourcesTests
{
    /// <summary>Verifies the dots per inch is found among other settings, with any white space and line ending.</summary>
    /// <param name="text">The resource text.</param>
    /// <param name="expected">The dots per inch.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("Xft.dpi:\t144\n", 144.0)]
    [Arguments("*.background: white\nXft.dpi: 192\nXft.hinting: 1\n", 192.0)]
    [Arguments("Xft.dpi:   96.5  \r\n", 96.5)]
    [Arguments("Xft.dpi: 120", 120.0)]
    [Arguments("Xft.dpi: 120\nXft.dpi: 240\n", 120.0)]
    [Arguments("Xft.hinting: 1\n", 0.0)]
    [Arguments("Xft.dpi: many\n", 0.0)]
    [Arguments("", 0.0)]
    public async Task ReadDpi_FindsTheSetting(string text, double expected) => await Assert.That(X11Resources.ReadDpi(Encoding.UTF8.GetBytes(text))).IsEqualTo(expected);
}
