// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Platform.MacOS.Cocoa;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Windowing.Tests;

/// <summary>How a file panel's filters become allowed extensions. Showing the panel needs a Mac, but this part is plain text work, so the tests run on every operating system.</summary>
[SupportedOSPlatform("macos")]
public sealed class CocoaFilePanelTests
{
    /// <summary>Patterns with an extension list that extension, without its dot, across every filter.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task PatternsListTheirExtensions()
    {
        FileFilter[] filters = [new("Documents", ["*.pdf", "*.txt"]), new("Pictures", ["photo.PNG"])];

        await Assert.That(CocoaFilePanel.ExtensionsOf(filters)).IsEquivalentTo(["pdf", "txt", "PNG"]);
    }

    /// <summary>No filters allow nothing in particular.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task NoFiltersLeaveThePanelOpen() => await Assert.That(CocoaFilePanel.ExtensionsOf([])).IsEmpty();

    /// <summary>A pattern with no extension, a trailing dot or a wildcard extension leaves the panel open, even after earlier extensions.</summary>
    /// <param name="open">The pattern that opens the panel.</param>
    /// <returns>A task.</returns>
    [Test]
    [Arguments("*")]
    [Arguments("name.")]
    [Arguments("*.*")]
    public async Task OpenPatternsLeaveThePanelOpen(string open)
    {
        FileFilter[] filters = [new("Some", ["*.pdf", open])];

        await Assert.That(CocoaFilePanel.ExtensionsOf(filters)).IsEmpty();
    }
}
