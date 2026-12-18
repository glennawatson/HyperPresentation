// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Icons;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks what the build's targets put beside and inside the tests' own program from its declared app icon.</summary>
public sealed class AppIconBuildTests
{
    /// <summary>The app id the tests' project declares.</summary>
    private const string Id = "org.hyperpresentation.IconTests";

    /// <summary>Verifies the desktop entry, the theme icons and the bundle icon beside the program, and the icon file inside it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Build_PutsTheIconFilesInTheOutput()
    {
        var output = AppContext.BaseDirectory;

        await Assert.That(File.Exists(Path.Combine(output, "share", "applications", $"{Id}.desktop"))).IsTrue();
        await Assert.That(File.Exists(Path.Combine(output, "share", "icons", "hicolor", "48x48", "apps", $"{Id}.png"))).IsTrue();
        await Assert.That(File.Exists(Path.Combine(output, $"{Id}.icns"))).IsTrue();
        await Assert.That(AppIconResources.Read(typeof(AppIconBuildTests).Assembly, AppIconResources.IconFile)).IsNotEmpty();
    }
}
