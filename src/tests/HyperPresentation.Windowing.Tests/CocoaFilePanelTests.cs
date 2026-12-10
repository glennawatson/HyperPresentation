// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Platform.MacOS.Cocoa;
using HyperPresentation.Windowing.Windows;
using CocoaCalls = HyperPresentation.Platform.MacOS.Cocoa.Cocoa;
using MacNative = HyperPresentation.Platform.MacOS.Cocoa.NativeMethods;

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

    /// <summary>
    /// A cancelled panel gives nothing, a chosen list of URLs gives their paths, and a chosen URL with no path is refused. A test cannot
    /// answer the panel, so the answers are read from real NSURL objects and from no panel at all, which Objective-C answers with nil.
    /// These run only on macOS.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task AnswersAreReadAsThePanelGivesThem()
    {
        if (!OperatingSystem.IsMacOS())
        {
            Skip.Test("AppKit only runs on macOS.");
            return;
        }

        const string chosen = "/Users/Shared/chosen.txt";
        var url = MacNative.Send(MacNative.GetClass("NSURL"), MacNative.Selector("fileURLWithPath:"), CocoaCalls.Text(chosen));
        var urls = MacNative.Send(MacNative.GetClass("NSArray"), MacNative.Selector("arrayWithObject:"), url);

        using (Assert.Multiple())
        {
            await Assert.That(CocoaFilePanel.Answered(0, 0, saving: false)).IsEmpty();
            await Assert.That(CocoaFilePanel.Answered(1, 0, saving: false)).IsEmpty();
            await Assert.That(static () => CocoaFilePanel.Answered(1, 0, saving: true)).Throws<IOException>();
            await Assert.That(CocoaFilePanel.PathsOf(urls)).IsEquivalentTo([chosen]);
            await Assert.That(CocoaFilePanel.ReadPath(url)).IsEqualTo(chosen);
        }
    }
}
