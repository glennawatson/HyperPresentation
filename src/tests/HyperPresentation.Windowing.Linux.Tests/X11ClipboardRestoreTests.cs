// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.Linux;
using HyperPresentation.Platform.Linux.X11;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks that a rebuilt window offers again what the lost one offered on the clipboard, and leaves another program's clipboard alone.</summary>
public sealed class X11ClipboardRestoreTests
{
    /// <summary>A window id no window has.</summary>
    private const nint NoSuchWindow = 1;

    /// <summary>Verifies nothing is offered when the lost window offered nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Restore_WithNothingOffered_OffersNothing()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var clipboard = Clipboard(harness, "NOTHING_OFFERED");

        clipboard.Restore(null, NoSuchWindow);

        await Assert.That(clipboard.Payload).IsNull();
    }

    /// <summary>Verifies the data is offered again when no program owns the clipboard.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Restore_WhenNobodyOwnsTheClipboard_OffersTheDataAgain()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var clipboard = Clipboard(harness, "NOBODY_OWNS");
        var payload = SelectionPayload.Files([]);

        clipboard.Restore(payload, NoSuchWindow);

        await Assert.That(clipboard.Payload).IsSameReferenceAs(payload);
    }

    /// <summary>Verifies the data is offered again when the lost window still owns the clipboard, as it does until the server notices its connection has gone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Restore_WhenTheLostWindowStillOwnsTheClipboard_OffersTheDataAgain()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var lost = Clipboard(harness, "LOST_WINDOW_OWNS");
        lost.SetPayload(SelectionPayload.Files([]));
        var rebuilt = Clipboard(harness, "LOST_WINDOW_OWNS");
        var payload = SelectionPayload.Files([]);

        rebuilt.Restore(payload, harness.Peer.Window);

        await Assert.That(rebuilt.Payload).IsSameReferenceAs(payload);
    }

    /// <summary>Verifies another program's clipboard is left alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Restore_WhenAnotherProgramOwnsTheClipboard_LeavesItAlone()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var other = Clipboard(harness, "ANOTHER_PROGRAM_OWNS");
        other.SetPayload(SelectionPayload.Files([]));
        var rebuilt = Clipboard(harness, "ANOTHER_PROGRAM_OWNS");

        rebuilt.Restore(SelectionPayload.Files([]), NoSuchWindow);

        await Assert.That(rebuilt.Payload).IsNull();
    }

    /// <summary>Makes a clipboard on its own selection, so tests do not share an owner.</summary>
    /// <param name="harness">The window and the peer program.</param>
    /// <param name="selection">The selection's name.</param>
    /// <returns>The clipboard.</returns>
    private static X11Clipboard Clipboard(X11WindowHarness harness, string selection)
    {
        var peer = harness.Peer;
        return new(peer.Display, peer.Window, new(peer.Atom($"HYPERPRESENTATION_{selection}"), peer.Atom("TARGETS"), peer.Atom("UTF8_STRING"), peer.Atom("HYPERPRESENTATION_PASTE")));
    }
}
