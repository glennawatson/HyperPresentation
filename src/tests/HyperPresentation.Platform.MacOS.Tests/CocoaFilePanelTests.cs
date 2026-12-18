// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.MacOS.Cocoa;
using HyperPresentation.Rendering.Metal.ObjectiveC;
using HyperPresentation.Testing.Cocoa;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Platform.MacOS.Tests;

/// <summary>How a file panel's filters become allowed extensions, and how its chosen files become paths. Showing the panel needs a person, so these parts are tested on their own.</summary>
public sealed class CocoaFilePanelTests
{
    /// <summary>Patterns with an extension list that extension, without its dot, across every filter.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task PatternsListTheirExtensions()
    {
        FileFilter[] filters = [new("Documents", ["*.pdf", "*.txt"]), new("Pictures", ["photo.PNG"])];

        await Assert.That(string.Join(",", CocoaFilePanel.ExtensionsOf(filters))).IsEqualTo("pdf,txt,PNG");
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

    /// <summary>Chosen file URLs give their paths, and a panel that gives no URL is refused, as a test cannot answer a real panel.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ChosenUrlsGiveTheirPaths()
    {
        const string chosen = "/Users/Shared/chosen.txt";
        using var url = NSUrl.CreateFileUrl(chosen);
        using var urls = NSArray.FromNSObjects(url);
        using var none = new NSArray();

        using (Assert.Multiple())
        {
            await Assert.That(string.Join(",", CocoaFilePanel.PathsOf(urls.Object))).IsEqualTo(chosen);
            await Assert.That(CocoaFilePanel.PathsOf(none.Object)).IsEmpty();
            await Assert.That(CocoaFilePanel.PathOf(url.Object)).IsEqualTo(chosen);
            await Assert.That(static () => CocoaFilePanel.PathOf(ObjectiveCObject.None)).Throws<IOException>();
        }
    }
}
