// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using CsCheck;
using HyperPresentation.Platform.Linux;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks files, pictures and drags out of a Wayland window against the compositor in the test, and the address list they travel as.</summary>
public sealed class WaylandClipboardDataTests
{
    /// <summary>The wl_keyboard key event, which gives the window the serial it copies with.</summary>
    private const int PointerButton = 3;

    /// <summary>The serial of the press the tests send.</summary>
    private const int Serial = 12;

    /// <summary>The number of files the tests copy.</summary>
    private const int Files = 2;

    /// <summary>The side of the picture the tests copy.</summary>
    private const int Side = 2;

    /// <summary>The longest path segment the fuzz test builds.</summary>
    private const int LongestSegment = 12;

    /// <summary>The request that starts a drag.</summary>
    private const string StartDragRequest = "wl_data_device.start_drag";

    /// <summary>The paths the tests copy, with characters an address has to escape.</summary>
    private static readonly string[] Paths = ["/tmp/a b#1.txt", "/tmp/é?.pdf"];

    /// <summary>Verifies copied files are offered as an address list and as text, and read back from the window itself.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CopiedFiles_AreOfferedAsAddressesAndReadBack()
    {
        using var harness = WaylandWindowHarness.Start();

        var copied = harness.Window.SetClipboardFiles(Paths);
        await Assert.That(harness.Flush()).IsTrue();
        var list = await ReadWhilePumping(harness, () => harness.Compositor.ReadSource(FileUris.ListType));
        var own = harness.Window.GetClipboardFiles();

        await Assert.That(copied).IsTrue();
        await Assert.That(FileUris.PathsOf(list!)).IsEquivalentTo(Paths);
        await Assert.That(own!.Length).IsEqualTo(Files);
    }

    /// <summary>Verifies files another application copied are read, and text-only clipboards give no files and no picture.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FilesFromAnotherApplication_AreRead()
    {
        using var harness = WaylandWindowHarness.Start();
        harness.Compositor.OfferClipboardData(FileUris.ListType, Encoding.UTF8.GetBytes(FileUris.ListOf(Paths)));
        await Assert.That(harness.Flush()).IsTrue();

        var files = harness.Window.GetClipboardFiles();
        harness.Compositor.OfferClipboard("just text");
        await Assert.That(harness.Flush()).IsTrue();
        var none = harness.Window.GetClipboardFiles();
        var noPicture = harness.Window.GetClipboardImage(CancellationToken.None);

        await Assert.That(files).IsEquivalentTo(Paths);
        await Assert.That(none).IsNull();
        await Assert.That(noPicture).IsNull();
    }

    /// <summary>Verifies a copied picture is offered as a PNG that decodes to the same pixels, and a pasted one is read the same way.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pictures_TravelAsPng()
    {
        using var harness = WaylandWindowHarness.Start();
        ClipboardImage picture = new(Side, Side, Enumerable.Range(0, Side * Side * ClipboardImage.BytesPerPixel).Select(static i => (byte)(i * Side)).ToArray());

        var copied = harness.Window.SetClipboardImage(picture, CancellationToken.None);
        await Assert.That(harness.Flush()).IsTrue();
        var png = await ReadWhilePumping(harness, () => harness.Compositor.ReadSourceBytes(SelectionPayload.ImageType));
        harness.Compositor.CancelSource();
        harness.Compositor.OfferClipboardData(SelectionPayload.ImageType, png!);
        await Assert.That(harness.Flush()).IsTrue();
        var pasted = harness.Window.GetClipboardImage(CancellationToken.None);

        await Assert.That(copied).IsTrue();
        await Assert.That(pasted!.Width).IsEqualTo(Side);
        await Assert.That(pasted.Rgba.ToArray()).IsEquivalentTo(picture.Rgba.ToArray());
    }

    /// <summary>Verifies a drag starts from a press with the files offered, and ends when the target is done.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StartFileDrag_NeedsAPress_AndOffersTheFiles()
    {
        using var harness = WaylandWindowHarness.Start();
        var beforePress = harness.Window.StartFileDrag(Paths);
        harness.Compositor.SendPointer(PointerButton, Serial, 0, 0x110, 1);
        await Assert.That(harness.Flush()).IsTrue();

        var started = harness.Window.StartFileDrag(Paths);
        await Assert.That(harness.Flush()).IsTrue();
        var list = await ReadWhilePumping(harness, () => harness.Compositor.ReadSource(FileUris.ListType));
        harness.Compositor.FinishDrag();
        await Assert.That(harness.Flush()).IsTrue();

        await Assert.That(beforePress).IsFalse();
        await Assert.That(started).IsTrue();
        await Assert.That(harness.Compositor.Count(StartDragRequest)).IsEqualTo(1);
        await Assert.That(FileUris.PathsOf(list!)).IsEquivalentTo(Paths);
        await Assert.That(harness.Compositor.Count("wl_data_source.destroy")).IsEqualTo(1);
    }

    /// <summary>Verifies nothing is copied or dragged for no files.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NoFiles_CopyNothing()
    {
        using var harness = WaylandWindowHarness.Start();

        await Assert.That(harness.Window.SetClipboardFiles([])).IsFalse();
        await Assert.That(harness.Window.StartFileDrag([])).IsFalse();
    }

    /// <summary>Verifies every path written into an address list is read back from it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ListOf_ThenPathsOf_GivesThePathsBack()
    {
        var checkedCases = 0;
        Gen.String[Gen.Char['!', '~'], 1, LongestSegment].Where(static segment => segment is not "." and not ".." && !segment.Contains('/', StringComparison.Ordinal)).Sample(
            segment =>
            {
                checkedCases++;
                var path = $"/tmp/{segment}";
                return FileUris.PathsOf(FileUris.ListOf([path])) is [var back] && back == path;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies any bytes pasted as a picture either decode or give nothing, and never throw.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task FromEncoded_AnyBytes_NeverThrows()
    {
        var checkedCases = 0;
        Gen.Byte.Array[0, LongestSegment * LongestSegment].Sample(
            bytes =>
            {
                checkedCases++;
                var image = ClipboardPictures.FromEncoded(bytes, CancellationToken.None);
                return image is null || image.IsComplete;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Reads from the compositor on another thread while the window pumps its events, so it can answer.</summary>
    /// <typeparam name="T">What is read.</typeparam>
    /// <param name="harness">The window and compositor.</param>
    /// <param name="read">The read, which blocks until the window has written.</param>
    /// <returns>What was read.</returns>
    private static async Task<T> ReadWhilePumping<T>(WaylandWindowHarness harness, Func<T> read)
    {
        var reading = Task.Run(read);
        await Assert.That(harness.PumpUntil(() => reading.IsCompleted)).IsTrue();
        return await reading;
    }
}
