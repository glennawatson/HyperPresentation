// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Copies and pastes text between an X11 window and another program, over the X selection protocol.</summary>
[NotInParallel]
public sealed class X11WindowClipboardTests
{
    /// <summary>The X event type that answers a request for a selection.</summary>
    private const int SelectionNotify = 31;

    /// <summary>The name of the clipboard selection.</summary>
    private const string Clipboard = "CLIPBOARD";

    /// <summary>The name of the type of UTF-8 text.</summary>
    private const string Utf8 = "UTF8_STRING";

    /// <summary>The name of the property the peer asks for the answer in.</summary>
    private const string Answer = "PEER_ANSWER";

    /// <summary>Text with characters outside ASCII, to show the text crosses as UTF-8.</summary>
    private const string Text = "héllo wörld €";

    /// <summary>Plain ASCII text.</summary>
    private const string Plain = "plain";

    /// <summary>The text another program offers.</summary>
    private const string PeerText = "from the other program";

    /// <summary>The bytes in two atoms, which Xlib hands over as C longs.</summary>
    private const int TwoAtomBytes = 16;

    /// <summary>The number of answers two requests bring.</summary>
    private const int KeyCount = 2;

    /// <summary>The bits in the elements of a property of atoms.</summary>
    private const int AtomBits = 32;

    /// <summary>Verifies text copied in the window is given to another program, which asks for UTF-8.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CopiedText_IsGivenToAnotherProgram()
    {
        using var harness = await X11WindowHarness.StartAsync();
        await CopyAsync(harness, Text);

        harness.Peer.RequestSelection(Clipboard, Utf8, Answer);

        await Assert.That(harness.PumpUntil(() => Answered(harness))).IsTrue();
        await Assert.That(harness.PeerEvents.First(static found => found.Type == SelectionNotify).Property).IsNotEqualTo(0L);
        await Assert.That(Encoding.UTF8.GetString(harness.Peer.ReadOwnProperty(Answer)!.Bytes)).IsEqualTo(Text);
        await Assert.That(harness.Window.GetClipboardText()).IsEqualTo(Text);
    }

    /// <summary>Verifies the window lists the types it can give, and gives Latin-1 text when asked for it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CopiedText_ListsItsTypes_AndGivesPlainText()
    {
        using var harness = await X11WindowHarness.StartAsync();
        await CopyAsync(harness, Plain);
        harness.Peer.RequestSelection(Clipboard, "TARGETS", Answer);
        await Assert.That(harness.PumpUntil(() => Answered(harness))).IsTrue();
        var types = harness.Peer.ReadOwnProperty(Answer)!;

        harness.Peer.RequestSelection(Clipboard, "STRING", Answer);
        await Assert.That(harness.PumpUntil(() => harness.PeerEvents.Count(static found => found.Type == SelectionNotify) == KeyCount)).IsTrue();
        var plain = harness.Peer.ReadOwnProperty(Answer)!;

        await Assert.That(types.Format).IsEqualTo(AtomBits);
        await Assert.That(types.Bytes.Length).IsEqualTo(TwoAtomBytes);
        await Assert.That(Encoding.UTF8.GetString(plain.Bytes)).IsEqualTo(Plain);
    }

    /// <summary>Verifies a request for a type the window cannot give, or one that names no property, is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Request_ForAnUnknownTypeOrWithoutAProperty_IsRefused()
    {
        using var harness = await X11WindowHarness.StartAsync();
        await CopyAsync(harness, Plain);

        harness.Peer.RequestSelection(Clipboard, "image/png", Answer);
        harness.Peer.RequestSelection(Clipboard, Utf8, null);

        await Assert.That(harness.PumpUntil(() => harness.PeerEvents.Count(static found => found.Type == SelectionNotify) == KeyCount)).IsTrue();
        await Assert.That(harness.PeerEvents.Where(static found => found.Type == SelectionNotify).All(static found => found.Property == 0)).IsTrue();
    }

    /// <summary>Verifies text copied in another program is pasted into the window, and that taking the clipboard from the window makes it forget its own text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Paste_AfterAnotherProgramTookTheClipboard_GivesItsText()
    {
        using var harness = await X11WindowHarness.StartAsync();
        await CopyAsync(harness, "mine");
        harness.Peer.OwnSelection(Clipboard);
        await Assert.That(harness.Flush()).IsTrue();

        var pasted = await PasteAsync(harness, PeerSelectionMode.Text);

        await Assert.That(pasted).IsEqualTo(PeerText);
    }

    /// <summary>Verifies a paste gives nothing when the owner refuses, answers with something that is not text, or does not answer.</summary>
    /// <param name="mode">How the owner answers.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(PeerSelectionMode.Refuse)]
    [Arguments(PeerSelectionMode.WrongFormat)]
    [Arguments(PeerSelectionMode.Silent)]
    [Arguments(PeerSelectionMode.Missing)]
    public async Task Paste_WhenTheOwnerDoesNotGiveText_GivesNothing(PeerSelectionMode mode)
    {
        using var harness = await X11WindowHarness.StartAsync();
        harness.Peer.OwnSelection(Clipboard);

        var pasted = await PasteAsync(harness, mode);

        await Assert.That(pasted).IsNull();
    }

    /// <summary>Verifies a paste gives nothing when nobody owns the clipboard.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Paste_WithNoOwner_GivesNothing()
    {
        using var harness = await X11WindowHarness.StartAsync();

        await Assert.That(harness.Window.GetClipboardText()).IsNull();
    }

    /// <summary>Verifies empty text is copied and given as nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CopiedEmptyText_IsGivenAsNothing()
    {
        using var harness = await X11WindowHarness.StartAsync();
        await CopyAsync(harness, string.Empty);

        harness.Peer.RequestSelection(Clipboard, Utf8, Answer);

        await Assert.That(harness.PumpUntil(() => Answered(harness))).IsTrue();
        await Assert.That(harness.Peer.ReadOwnProperty(Answer)!.Bytes.Length).IsEqualTo(0);
    }

    /// <summary>Verifies text cannot be missing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SetClipboardText_NeedsText()
    {
        using var harness = await X11WindowHarness.StartAsync();

        await Assert.That(() => harness.Window.SetClipboardText(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Tells whether the peer has been answered.</summary>
    /// <param name="harness">The harness.</param>
    /// <returns><see langword="true"/> when a selection notify arrived.</returns>
    private static bool Answered(X11WindowHarness harness) => harness.PeerEvents.Any(static found => found.Type == SelectionNotify);

    /// <summary>
    /// Copies text in the window and waits until the server records the window as the clipboard's owner. The window only flushes its
    /// claim, so a request the peer sends on its own connection straight after could reach the server first and find no owner.
    /// </summary>
    /// <param name="harness">The harness.</param>
    /// <param name="text">The text to copy.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    private static async Task CopyAsync(X11WindowHarness harness, string text)
    {
        harness.Window.SetClipboardText(text);
        var window = (nint)harness.Window.NativeHandle;
        await Assert.That(harness.PumpUntil(() => harness.Peer.SelectionOwner(Clipboard) == window)).IsTrue();
    }

    /// <summary>Pastes into the window while the peer owns the clipboard and answers the way a mode says.</summary>
    /// <param name="harness">The harness.</param>
    /// <param name="mode">How the peer answers.</param>
    /// <returns>The text pasted.</returns>
    private static async Task<string?> PasteAsync(X11WindowHarness harness, PeerSelectionMode mode)
    {
        using var stop = new CancellationTokenSource();
        var serving = X11PeerServer.ServeAsync(harness.Peer, mode, PeerText, stop.Token);
        var pasted = harness.Window.GetClipboardText();
        await stop.CancelAsync();
        await serving;
        return pasted;
    }
}
