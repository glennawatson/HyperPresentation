// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Text;
using CsCheck;
using HyperPresentation.Platform.Linux;
using HyperPresentation.Platform.Linux.X11;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks files, pictures and drags out of an X11 window against another program on the same server, and the message bytes they use.</summary>
public sealed class X11ClipboardDataTests
{
    /// <summary>The X event type that answers a request for a selection.</summary>
    private const int SelectionNotify = 31;

    /// <summary>The name of the clipboard selection.</summary>
    private const string Clipboard = "CLIPBOARD";

    /// <summary>The name of the drag's selection.</summary>
    private const string DragSelection = "XdndSelection";

    /// <summary>The name of the property the peer asks for the answer in.</summary>
    private const string Answer = "PEER_ANSWER";

    /// <summary>The side of the picture the tests copy.</summary>
    private const int Side = 2;

    /// <summary>The number of values in a client message.</summary>
    private const int Values = 5;

    /// <summary>The paths the tests copy.</summary>
    private static readonly string[] Paths = ["/tmp/a b#1.txt", "/tmp/é.pdf"];

    /// <summary>Verifies copied files are given to another program as an address list, and read back by the window itself.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CopiedFiles_AreGivenToAnotherProgram()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var copied = harness.Window.SetClipboardFiles(Paths);
        var window = (nint)harness.Window.NativeHandle;
        await Assert.That(harness.PumpUntil(() => harness.Peer.SelectionOwner(Clipboard) == window)).IsTrue();

        harness.Peer.RequestSelection(Clipboard, FileUris.ListType, Answer);
        await Assert.That(harness.PumpUntil(() => Answered(harness))).IsTrue();
        var list = Encoding.UTF8.GetString(harness.Peer.ReadOwnProperty(Answer)!.Bytes);

        await Assert.That(copied).IsTrue();
        await Assert.That(FileUris.PathsOf(list)).IsEquivalentTo(Paths);
        await Assert.That(harness.Window.GetClipboardFiles()).IsEquivalentTo(Paths);
        await Assert.That(harness.Window.SetClipboardFiles([])).IsFalse();
    }

    /// <summary>Verifies a copied picture is offered as a PNG and read back by the window itself.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CopiedPicture_IsGivenAsPng()
    {
        using var harness = await X11WindowHarness.StartAsync();
        ClipboardImage picture = new(Side, Side, new byte[Side * Side * ClipboardImage.BytesPerPixel]);

        var copied = harness.Window.SetClipboardImage(picture, CancellationToken.None);
        var window = (nint)harness.Window.NativeHandle;
        await Assert.That(harness.PumpUntil(() => harness.Peer.SelectionOwner(Clipboard) == window)).IsTrue();
        var own = harness.Window.GetClipboardImage(CancellationToken.None);

        await Assert.That(copied).IsTrue();
        await Assert.That(own!.Width).IsEqualTo(Side);
        await Assert.That(harness.Window.GetClipboardFiles()).IsNull();
    }

    /// <summary>Verifies a drag out of the window owns the drag selection and gives the files to a program that asks for them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StartFileDrag_OwnsTheSelection_AndGivesTheFiles()
    {
        using var harness = await X11WindowHarness.StartAsync();
        harness.Window.Show();
        await Assert.That(harness.Settle()).IsTrue();

        var started = harness.Window.StartFileDrag(Paths);
        var again = harness.Window.StartFileDrag(Paths);
        var window = (nint)harness.Window.NativeHandle;
        await Assert.That(harness.PumpUntil(() => harness.Peer.SelectionOwner(DragSelection) == window)).IsTrue();
        harness.Peer.RequestSelection(DragSelection, FileUris.ListType, Answer);
        await Assert.That(harness.PumpUntil(() => Answered(harness))).IsTrue();
        var list = Encoding.UTF8.GetString(harness.Peer.ReadOwnProperty(Answer)!.Bytes);

        await Assert.That(started).IsTrue();
        await Assert.That(again).IsFalse();
        await Assert.That(FileUris.PathsOf(list)).IsEquivalentTo(Paths);
        await Assert.That(harness.Window.StartFileDrag([])).IsFalse();
    }

    /// <summary>Verifies a client message written for a drag step reads back with its type, source and flags.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ClientMessage_WrittenThenRead_GivesTheValuesBack()
    {
        var checkedCases = 0;
        Gen.Long.Select(Gen.Long, Gen.Long).Sample(
            triple =>
            {
                checkedCases++;
                Span<byte> message = stackalloc byte[X11EventBytes.XEventSize];
                Span<long> values = stackalloc long[Values];
                values.Clear();
                values[0] = triple.Item2;
                values[1] = triple.Item3;
                X11EventBytes.WriteClientMessage(message, 1, triple.Item1, values);
                return X11EventBytes.TryReadReply(message, out var type, out var source, out var flags)
                    && type == triple.Item1 && source == triple.Item2 && flags == triple.Item3;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies any bytes read as a reply or a pointer place never throw, and short bytes are refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ReplyAndRootPointReaders_AnyBytes_NeverThrow()
    {
        var checkedCases = 0;
        Gen.Byte.Array[0, X11EventBytes.XEventSize].Sample(
            raw =>
            {
                checkedCases++;
                var reply = X11EventBytes.TryReadReply(raw, out _, out _, out _);
                var point = X11EventBytes.TryReadRootPoint(raw, out _, out _);
                return raw.Length >= X11EventBytes.XEventSize ? point : !reply && !point;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies the place of the pointer is read from the offsets XMotionEvent uses.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryReadRootPoint_ReadsTheRootCoordinates()
    {
        const int RootX = 72;
        const int Left = 320;
        const int Top = 200;
        var raw = new byte[X11EventBytes.XEventSize];
        MemoryMarshal.Write(raw.AsSpan(RootX), Left);
        MemoryMarshal.Write(raw.AsSpan(RootX + sizeof(int)), Top);

        var read = X11EventBytes.TryReadRootPoint(raw, out var x, out var y);

        await Assert.That(read).IsTrue();
        await Assert.That(x).IsEqualTo(Left);
        await Assert.That(y).IsEqualTo(Top);
    }

    /// <summary>Verifies the old <c>STRING</c> type gets one Latin-1 byte for each character it has and a question mark for each it lacks.</summary>
    [Test]
    public void ToLatin1_AnyText_WritesOneByteForEachCharacterLatin1Holds() =>
        Gen.OneOf(Gen.Char[' ', 'ÿ'], Gen.Char['Ā', '퟿']).Array[0, 32].Sample(
            static characters =>
            {
                var written = X11Selections.ToLatin1(Encoding.UTF8.GetBytes(characters));

                return written.Length == characters.Length && written.Index().All(found => found.Item == (characters[found.Index] <= 'ÿ' ? characters[found.Index] : '?'));
            });

    /// <summary>Tells whether the peer has been answered.</summary>
    /// <param name="harness">The harness.</param>
    /// <returns><see langword="true"/> once an answer arrived.</returns>
    private static bool Answered(X11WindowHarness harness) => harness.PeerEvents.Any(static found => found.Type == SelectionNotify);
}
