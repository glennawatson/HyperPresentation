// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using HyperPresentation.Platform.Linux;
using LinuxNative = HyperPresentation.Platform.Linux.X11.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Checks clipboard and drag data too large for one request, moved the ICCCM <c>INCR</c> way between an X11 window and another program,
/// in both directions.
/// </summary>
public sealed class X11IncrementalTransferTests
{
    /// <summary>The X event type that answers a request for a selection.</summary>
    private const int SelectionNotify = 31;

    /// <summary>The name of the clipboard selection.</summary>
    private const string Clipboard = "CLIPBOARD";

    /// <summary>The name of the drag's selection.</summary>
    private const string DragSelection = "XdndSelection";

    /// <summary>The name of the property the peer asks for the answer in.</summary>
    private const string Answer = "PEER_ANSWER";

    /// <summary>The characters in each path of a long list.</summary>
    private const int PathLength = 1000;

    /// <summary>The bytes of a unit of the request size.</summary>
    private const int UnitBytes = 4;

    /// <summary>How far past the longest request the data goes.</summary>
    private const int Beyond = 1 << 20;

    /// <summary>The XDND protocol version shifted to its place in XdndEnter.</summary>
    private const long Version = 5L << 24;

    /// <summary>The pieces a hanging owner sends before it goes quiet.</summary>
    private const int PiecesBeforeHanging = 1;

    /// <summary>Verifies a clipboard text above the longest request is handed to another program in pieces.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CopiedText_AboveTheRequestLimit_IsSentInPieces()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var text = Text(harness);
        harness.Window.SetClipboardText(text);
        var window = (nint)harness.Window.NativeHandle;
        await Assert.That(harness.PumpUntil(() => harness.Peer.SelectionOwner(Clipboard) == window)).IsTrue();

        harness.Peer.RequestSelection(Clipboard, "UTF8_STRING", Answer);
        var received = Receive(harness);

        await Assert.That(received.Length).IsEqualTo(text.Length);
        await Assert.That(received.AsSpan().SequenceEqual(Encoding.UTF8.GetBytes(text))).IsTrue();
    }

    /// <summary>Verifies a long file list dragged out of the window is handed over in pieces.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DraggedFiles_AboveTheRequestLimit_AreSentInPieces()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var paths = Paths(harness);
        harness.Window.Show();
        await Assert.That(harness.Settle()).IsTrue();
        await Assert.That(harness.Window.StartFileDrag(paths)).IsTrue();
        var window = (nint)harness.Window.NativeHandle;
        await Assert.That(harness.PumpUntil(() => harness.Peer.SelectionOwner(DragSelection) == window)).IsTrue();

        harness.Peer.RequestSelection(DragSelection, FileUris.ListType, Answer);
        var received = Receive(harness);

        await Assert.That(FileUris.PathsOf(Encoding.UTF8.GetString(received)).AsSpan().SequenceEqual(paths)).IsTrue();
    }

    /// <summary>Verifies a clipboard text above the longest request is pasted from another program in pieces.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OfferedText_AboveTheRequestLimit_IsPasted()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var text = Text(harness);
        harness.Peer.OwnSelection(Clipboard);
        using var stop = new CancellationTokenSource();
        var owner = new X11IncrementalPeer(harness.Peer, Encoding.UTF8.GetBytes(text), int.MaxValue);
        var serving = Task.Run(() => owner.ServeAsync(stop.Token));

        var pasted = harness.Window.GetClipboardText();
        await stop.CancelAsync();
        await serving;

        await Assert.That(pasted?.Length).IsEqualTo(text.Length);
        await Assert.That(pasted == text).IsTrue();
    }

    /// <summary>Verifies a paste is given up when the other program stops half way.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OfferedText_WhenTheOwnerStops_PastesNothing()
    {
        using var harness = await X11WindowHarness.StartAsync();
        harness.Peer.OwnSelection(Clipboard);
        using var stop = new CancellationTokenSource();
        var owner = new X11IncrementalPeer(harness.Peer, new byte[Beyond], PiecesBeforeHanging);
        var serving = Task.Run(() => owner.ServeAsync(stop.Token));

        var pasted = harness.Window.GetClipboardText();
        await stop.CancelAsync();
        await serving;

        await Assert.That(pasted).IsNull();
    }

    /// <summary>Verifies a paste is refused when its pieces are not bytes, or add up to more than is ever held.</summary>
    /// <param name="format">The bits in each item of a piece.</param>
    /// <param name="length">The bytes offered.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(32, 1 << 20)]
    [Arguments(8, HyperPresentation.Platform.Linux.X11.X11IncrementalReceive.MostBytes + 1)]
    public async Task OfferedText_InPiecesThatCannotBeHeld_PastesNothing(int format, int length)
    {
        using var harness = await X11WindowHarness.StartAsync();
        harness.Peer.OwnSelection(Clipboard);
        using var stop = new CancellationTokenSource();
        var owner = new X11IncrementalPeer(harness.Peer, new byte[length], int.MaxValue) { Format = format };
        var serving = Task.Run(() => owner.ServeAsync(stop.Token));

        var pasted = harness.Window.GetClipboardText();
        await stop.CancelAsync();
        await serving;

        await Assert.That(pasted).IsNull();
    }

    /// <summary>Verifies a long file list dropped on the window is received in pieces.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DroppedFiles_AboveTheRequestLimit_AreReceived()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var paths = Paths(harness);
        var window = (nint)harness.Window.NativeHandle;
        harness.Peer.OwnSelection(DragSelection);
        Drag(harness, window, harness.Peer.Window);
        using var stop = new CancellationTokenSource();
        var owner = new X11IncrementalPeer(harness.Peer, Encoding.UTF8.GetBytes(FileUris.ListOf(paths)), int.MaxValue);
        var serving = Task.Run(() => owner.ServeAsync(stop.Token));

        var dropped = harness.PumpWindowUntil(() => harness.Drops.Count > 0);
        await stop.CancelAsync();
        await serving;

        await Assert.That(dropped).IsTrue();
        await Assert.That(harness.Drops[0].AsSpan().SequenceEqual(paths)).IsTrue();
    }

    /// <summary>Verifies a long file list dragged from the window and dropped on itself arrives, though one program both sends and receives.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DraggedFiles_DroppedOnTheWindowItself_Arrive()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var paths = Paths(harness);
        var window = (nint)harness.Window.NativeHandle;
        harness.Window.Show();
        await Assert.That(harness.Settle()).IsTrue();
        await Assert.That(harness.Window.StartFileDrag(paths)).IsTrue();

        Drag(harness, window, window);

        await Assert.That(harness.PumpWindowUntil(() => harness.Drops.Count > 0)).IsTrue();
        await Assert.That(harness.Drops[0].AsSpan().SequenceEqual(paths)).IsTrue();
    }

    /// <summary>Gets how many bytes are more than one request carries on the server.</summary>
    /// <param name="harness">The window and its server.</param>
    /// <returns>The length.</returns>
    private static int AboveTheLimit(X11WindowHarness harness)
    {
        var units = LinuxNative.XExtendedMaxRequestSize(harness.Peer.Display);
        units = units > 0 ? units : LinuxNative.XMaxRequestSize(harness.Peer.Display);
        return checked((int)(units * UnitBytes) + Beyond);
    }

    /// <summary>Makes a text longer than a request, whose parts differ so a lost or repeated piece shows.</summary>
    /// <param name="harness">The window and its server.</param>
    /// <returns>The text.</returns>
    private static string Text(X11WindowHarness harness) =>
        string.Create(AboveTheLimit(harness), 0, static (characters, _) =>
        {
            for (var i = 0; i < characters.Length; i++)
            {
                characters[i] = (char)('a' + (i % PathLength % ('z' - 'a')));
            }
        });

    /// <summary>Makes a list of paths longer than a request.</summary>
    /// <param name="harness">The window and its server.</param>
    /// <returns>The paths.</returns>
    private static string[] Paths(X11WindowHarness harness)
    {
        var paths = new string[(AboveTheLimit(harness) / PathLength) + 1];
        var name = new string('n', PathLength);
        for (var i = 0; i < paths.Length; i++)
        {
            paths[i] = $"/tmp/{i}-{name}";
        }

        return paths;
    }

    /// <summary>Sends the window the messages of a drag that enters, moves and drops.</summary>
    /// <param name="harness">The window and its server.</param>
    /// <param name="window">The window dropped on.</param>
    /// <param name="source">The window the drag comes from.</param>
    private static void Drag(X11WindowHarness harness, nint window, nint source)
    {
        var list = harness.Peer.Atom(FileUris.ListType);
        harness.Peer.SendMessage(window, new("XdndEnter", source, Version, list, 0, 0));
        harness.Peer.SendMessage(window, new("XdndPosition", source, 0, 0, 0, harness.Peer.Atom("XdndActionCopy")));
        harness.Peer.SendMessage(window, new("XdndDrop", source, 0, 0, 0, 0));
    }

    /// <summary>Takes the answer to a request as a program that knows <c>INCR</c> does, pumping the window so it can send.</summary>
    /// <param name="harness">The window and the peer.</param>
    /// <returns>The bytes.</returns>
    /// <exception cref="InvalidOperationException">The window did not answer with an incremental transfer, or stopped.</exception>
    private static byte[] Receive(X11WindowHarness harness)
    {
        const int LongFormat = 32;
        if (!harness.PumpUntil(() => harness.PeerEvents.Any(static found => found.Type == SelectionNotify)))
        {
            throw new InvalidOperationException("The window did not answer.");
        }

        if (harness.Peer.ReadOwnProperty(Answer) is not { Format: LongFormat })
        {
            throw new InvalidOperationException("The answer was not an incremental transfer.");
        }

        using var all = new MemoryStream();
        var finished = false;
        var done = harness.PumpWindowUntil(() =>
        {
            if (harness.Peer.ReadOwnProperty(Answer) is not { } piece)
            {
                return false;
            }

            all.Write(piece.Bytes);
            finished = piece.Bytes.Length == 0;
            return finished;
        });

        return done ? all.ToArray() : throw new InvalidOperationException("The transfer stopped.");
    }
}
