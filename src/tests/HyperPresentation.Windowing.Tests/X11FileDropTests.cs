// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.Linux;
using HyperPresentation.Platform.Linux.X11;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using ReactiveUI.Primitives;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Files dragged from a file manager and dropped on the X11 window arrive as a list of paths, over the drag and drop protocol.</summary>
[NotInParallel]
public sealed class X11FileDropTests
{
    /// <summary>The longest the test waits for the server, in seconds.</summary>
    private const double TimeoutSeconds = 20;

    /// <summary>The first file dropped.</summary>
    private const string FirstPath = "/tmp/hyperpresentation drop/first.txt";

    /// <summary>The second file dropped.</summary>
    private const string SecondPath = "/tmp/hyperpresentation drop/second.txt";

    /// <summary>The number of files the source offers.</summary>
    private const int DropCount = 2;

    /// <summary>A list of addresses becomes the paths of the files in it.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task AddressListBecomesPaths()
    {
        var paths = FileUris.PathsOf("# a comment\r\nfile:///tmp/a%20b.txt\r\nhttps://example.com/c.txt\r\n");
        await Assert.That(paths.Length).IsEqualTo(1);
        await Assert.That(paths[0]).IsEqualTo("/tmp/a b.txt");
    }

    /// <summary>A drop over the window asks the source for the files, and the window publishes them.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task DroppedFilesArriveFromTheSource()
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(TimeoutSeconds));
        if (await XServerHost.GetDisplayAsync(limit.Token) is not { } name)
        {
            Skip.Test("No X server program is available.");
            return;
        }

        string[] received = [];
        using var window = new X11Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge(), null, name);
        using var following = window.FileDrops.SubscribeSafe(files => received = [.. files], static error => throw new InvalidOperationException("A window signal failed.", error));
        window.Show();
        X11DragSource.Drag(name, window, () => received.Length > 0);

        await Assert.That(received.Length).IsEqualTo(DropCount);
        await Assert.That(received[0]).IsEqualTo(FirstPath);
        await Assert.That(received[1]).IsEqualTo(SecondPath);
    }
}
