// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks the Wayland clipboard and file drops against a compositor that runs in the test.</summary>
[NotInParallel]
public sealed class WaylandClipboardTests
{
    /// <summary>The kind of data a drag of files offers.</summary>
    private const string UriList = "text/uri-list";

    /// <summary>The text the compositor puts on the clipboard.</summary>
    private const string OutsideText = "copied elsewhere";

    /// <summary>The text the window puts on the clipboard.</summary>
    private const string OwnText = "copied by the window";

    /// <summary>The kind of text the window offers.</summary>
    private const string TextType = "text/plain;charset=utf-8";

    /// <summary>The interface name of the data device.</summary>
    private const string DataDevice = "wl_data_device";

    /// <summary>A text larger than the window will read.</summary>
    private const int HugeText = 5 * 1024 * 1024;

    /// <summary>The most text the window reads, in characters, at least.</summary>
    private const int PasteLimit = 4 * 1024 * 1024;

    /// <summary>The wl_data_device.enter event.</summary>
    private const int DeviceEnter = 1;

    /// <summary>The wl_data_device.motion event, which the window does not use.</summary>
    private const int DeviceMotion = 3;

    /// <summary>The wl_data_device.selection event.</summary>
    private const int DeviceSelection = 5;

    /// <summary>The wl_data_source.send event.</summary>
    private const int SourceSend = 1;

    /// <summary>An object id the window never made.</summary>
    private const uint UnknownObject = 0xFFFFFF00;

    /// <summary>The name of the request that says a drop is done with.</summary>
    private const string FinishRequest = "wl_data_offer.finish";

    /// <summary>The name of the request that offers a kind of data.</summary>
    private const string OfferRequest = "wl_data_source.offer";

    /// <summary>Verifies text another program copied can be read, and an emptied clipboard reads as nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetClipboardText_ReadsWhatAnotherProgramCopied()
    {
        using var harness = WaylandWindowHarness.Start();
        await Assert.That(harness.Window.GetClipboardText()).IsNull();

        harness.Compositor.OfferClipboard(OutsideText);
        await Assert.That(harness.Flush()).IsTrue();
        var copied = harness.Window.GetClipboardText();
        harness.Compositor.ClearClipboard();
        await Assert.That(harness.Flush()).IsTrue();

        await Assert.That(copied).IsEqualTo(OutsideText);
        await Assert.That(harness.Window.GetClipboardText()).IsNull();
    }

    /// <summary>Verifies a second offer replaces the first, and that the window gives the first one up.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetClipboardText_FollowsTheNewestOffer()
    {
        using var harness = WaylandWindowHarness.Start();

        harness.Compositor.OfferClipboard("first");
        harness.Compositor.OfferClipboard("second");
        await Assert.That(harness.Flush()).IsTrue();

        await Assert.That(harness.Window.GetClipboardText()).IsEqualTo("second");
        await Assert.That(harness.Compositor.Count("wl_data_offer.destroy")).IsGreaterThanOrEqualTo(1);
    }

    /// <summary>Verifies the text the window copies is offered in each kind of text and can be read by another program.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SetClipboardText_OffersTheTextToAnotherProgram()
    {
        using var harness = WaylandWindowHarness.Start();

        harness.Window.SetClipboardText(OwnText);
        await Assert.That(harness.Flush()).IsTrue();
        var reading = Task.Run(() => harness.Compositor.ReadSource(TextType));
        await Assert.That(harness.PumpUntil(() => reading.IsCompleted)).IsTrue();
        var received = await reading;

        await Assert.That(received).IsEqualTo(OwnText);
        await Assert.That(harness.Compositor.Count(OfferRequest)).IsGreaterThanOrEqualTo(1);
        await Assert.That(harness.Compositor.Count("wl_data_device.set_selection")).IsEqualTo(1);
        await Assert.That(harness.Window.GetClipboardText()).IsEqualTo(OwnText);
    }

    /// <summary>Verifies that empty copied text reaches another program as an empty pipe that is closed, which the fake reads as no text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SetClipboardText_EmptyText_IsReadAsEmpty()
    {
        using var harness = WaylandWindowHarness.Start();

        harness.Window.SetClipboardText(string.Empty);
        await Assert.That(harness.Flush()).IsTrue();
        var reading = Task.Run(() => harness.Compositor.ReadSource(TextType));
        await Assert.That(harness.PumpUntil(() => reading.IsCompleted)).IsTrue();

        await Assert.That(await reading).IsNull();
    }

    /// <summary>Verifies a compositor with no clipboard leaves copying and pasting as no-ops.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Clipboard_WithoutADataDevice_DoesNothing()
    {
        using var harness = WaylandWindowHarness.Start(new() { HasDataDevice = false });

        harness.Window.SetClipboardText(OwnText);

        await Assert.That(harness.Compositor.Count("wl_data_device.set_selection")).IsEqualTo(0);
        await Assert.That(harness.Window.GetClipboardText()).IsNull();
    }

    /// <summary>Verifies a drop of files is published as paths, and the source is told it is done.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Drop_OfFiles_PublishesThePaths()
    {
        using var harness = WaylandWindowHarness.Start();

        harness.Compositor.StartDrag(UriList, "file:///tmp/one.txt\r\nfile:///tmp/two%20x.txt\r\n");
        await Assert.That(harness.Flush()).IsTrue();
        harness.Compositor.DropDrag();
        await Assert.That(harness.PumpUntil(() => harness.Drops.Count > 0)).IsTrue();

        // The window publishes the drop before it tells the source it is finished, so the compositor's thread may not have read that
        // request yet.
        await Assert.That(harness.PumpUntil(() => harness.Compositor.Count(FinishRequest) > 0)).IsTrue();

        await Assert.That(harness.Drops[0]).IsEquivalentTo(["/tmp/one.txt", "/tmp/two x.txt"]);
        await Assert.That(harness.Compositor.Count("wl_data_offer.accept")).IsEqualTo(1);
        await Assert.That(harness.Compositor.Count("wl_data_offer.set_actions")).IsEqualTo(1);
        await Assert.That(harness.Compositor.Count(FinishRequest)).IsEqualTo(1);
    }

    /// <summary>Verifies a drag that is not files is not taken, and a drag that leaves is let go.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Drag_OfSomethingElse_IsNotTaken()
    {
        using var harness = WaylandWindowHarness.Start();

        harness.Compositor.StartDrag("image/png", "not files");
        harness.Compositor.DropDrag();
        await Assert.That(harness.Flush()).IsTrue();
        harness.Compositor.StartDrag(UriList, "file:///tmp/gone.txt");
        harness.Compositor.LeaveDrag();
        harness.Compositor.DropDrag();
        await Assert.That(harness.Flush()).IsTrue();

        await Assert.That(harness.Drops.Count).IsEqualTo(0);
        await Assert.That(harness.Compositor.Count(FinishRequest)).IsEqualTo(0);
        await Assert.That(harness.Compositor.Count("wl_data_offer.destroy")).IsGreaterThanOrEqualTo(1);
    }

    /// <summary>Verifies a drop whose list holds no files publishes nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Drop_OfAnEmptyList_PublishesNothing()
    {
        using var harness = WaylandWindowHarness.Start();

        harness.Compositor.StartDrag(UriList, "# nothing here\r\n");
        await Assert.That(harness.Flush()).IsTrue();
        harness.Compositor.DropDrag();
        await Assert.That(harness.Flush()).IsTrue();

        await Assert.That(harness.Drops.Count).IsEqualTo(0);
        await Assert.That(harness.Compositor.Count(FinishRequest)).IsEqualTo(1);
    }

    /// <summary>Verifies an empty clipboard text reads as nothing, and a very large one is cut off at the limit.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetClipboardText_HandlesEmptyAndHugeText()
    {
        using var harness = WaylandWindowHarness.Start();

        harness.Compositor.OfferClipboard(string.Empty);
        await Assert.That(harness.Flush()).IsTrue();
        var empty = harness.Window.GetClipboardText();
        harness.Compositor.OfferClipboard(new('x', HugeText));
        await Assert.That(harness.Flush()).IsTrue();
        var huge = harness.Window.GetClipboardText();

        await Assert.That(empty).IsNull();
        await Assert.That(huge!.Length).IsGreaterThanOrEqualTo(PasteLimit);
    }

    /// <summary>Verifies events the clipboard does not use are ignored, and the same offer chosen twice is kept.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnusedEvents_AreIgnored()
    {
        using var harness = WaylandWindowHarness.Start();
        var compositor = harness.Compositor;

        // Object 0 is never a real object, so an event for it matches no clipboard object, even before there is a selection.
        compositor.SendTo(0, 0);
        compositor.OfferClipboard(OutsideText);
        compositor.SendTo(compositor.IdOf(DataDevice), DeviceMotion, 0, 0, 0);
        compositor.SendTo(UnknownObject, 0);
        await Assert.That(harness.Flush()).IsTrue();
        var before = harness.Window.GetClipboardText();

        // A compositor names each offer once; a repeat carries no description, so it holds no text the window knows how to ask for.
        compositor.SendTo(compositor.IdOf(DataDevice), DeviceSelection, compositor.LastOffer);
        await Assert.That(harness.Flush()).IsTrue();

        await Assert.That(before).IsEqualTo(OutsideText);
        await Assert.That(harness.Window.GetClipboardText()).IsNull();
    }

    /// <summary>Verifies a drag that arrives with no offer is not taken, and a drop whose list is empty publishes nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Drag_WithNoOfferOrNoFiles_PublishesNothing()
    {
        using var harness = WaylandWindowHarness.Start();
        var compositor = harness.Compositor;

        compositor.SendTo(compositor.IdOf(DataDevice), DeviceEnter, 0, 0, 0, 0, 0);
        compositor.DropDrag();
        compositor.StartDrag(UriList, string.Empty);
        compositor.DropDrag();
        await Assert.That(harness.Flush()).IsTrue();

        await Assert.That(harness.Drops.Count).IsEqualTo(0);
    }

    /// <summary>Verifies a request for the text with no pipe, and a pipe that is closed before the text is written, do no harm.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Source_WithoutAPipeOrWithAClosedPipe_DoesNoHarm()
    {
        using var harness = WaylandWindowHarness.Start();
        var compositor = harness.Compositor;
        harness.Window.SetClipboardText(OwnText);
        await Assert.That(harness.Flush()).IsTrue();

        compositor.SendEvent("wl_data_source", 0);
        compositor.SendEvent("wl_data_source", SourceSend);
        compositor.HangUpOnSource(TextType);
        await Assert.That(harness.Flush()).IsTrue();

        await Assert.That(harness.Window.GetClipboardText()).IsEqualTo(OwnText);
    }

    /// <summary>Verifies another program taking the clipboard ends the window's ownership.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Cancelled_SourceIsLetGo()
    {
        using var harness = WaylandWindowHarness.Start();
        harness.Window.SetClipboardText(OwnText);
        await Assert.That(harness.Flush()).IsTrue();

        harness.Compositor.CancelSource();
        await Assert.That(harness.Flush()).IsTrue();

        await Assert.That(harness.Compositor.Count("wl_data_source.destroy")).IsEqualTo(1);
    }
}
