// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Tests;

/// <summary>Drags things over an X11 window and drops them, playing the program that is the source of the drag.</summary>
[NotInParallel]
public sealed class X11WindowDropTests
{
    /// <summary>The X event type that answers a request for a selection.</summary>
    private const int SelectionNotify = 31;

    /// <summary>The type of an XDND enter message.</summary>
    private const string Enter = "XdndEnter";

    /// <summary>The type of an XDND position message.</summary>
    private const string Position = "XdndPosition";

    /// <summary>The type of an XDND leave message.</summary>
    private const string Leave = "XdndLeave";

    /// <summary>The type of an XDND drop message.</summary>
    private const string Drop = "XdndDrop";

    /// <summary>The name of the type that lists files.</summary>
    private const string UriList = "text/uri-list";

    /// <summary>The name of the type of plain text.</summary>
    private const string PlainText = "text/plain";

    /// <summary>The name of the selection a drag is read from.</summary>
    private const string DragSelection = "XdndSelection";

    /// <summary>The version of the protocol, shifted to where an enter message keeps it.</summary>
    private const long VersionFive = 5L << 24;

    /// <summary>The version before the one that lists types on the source window, shifted to where an enter message keeps it.</summary>
    private const long VersionThree = 3L << 24;

    /// <summary>The flag that says the drag offers more than three types.</summary>
    private const long MoreTypes = 1;

    /// <summary>The flag of a status or finished message that says the drop is taken.</summary>
    private const long Taken = 1;

    /// <summary>The place of the first offered type in an enter message.</summary>
    private const long NoType = 0;

    /// <summary>The replies a drop brings: the status of the position and the finish of the drop.</summary>
    private const int StatusAndFinished = 2;

    /// <summary>Verifies a drag of files is accepted until it leaves, and one that follows after it left is not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Offer_OfFiles_IsAcceptedUntilItLeaves()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var peer = harness.Peer;
        var uriList = peer.Atom(UriList);
        var target = (nint)harness.Window.NativeHandle;

        peer.SendMessage(target, new(Enter, peer.Window, VersionFive, uriList, NoType, NoType));
        peer.SendMessage(target, new(Position, peer.Window, 0, 0, 0, 0));
        peer.SendMessage(target, new(Leave, peer.Window, 0, 0, 0, 0));
        peer.SendMessage(target, new(Position, peer.Window, 0, 0, 0, 0));

        await Assert.That(harness.PumpUntil(() => Statuses(harness).Count == 2)).IsTrue();
        await Assert.That(Statuses(harness)[0]).IsEqualTo(Taken);
        await Assert.That(Statuses(harness)[1]).IsEqualTo(0L);
    }

    /// <summary>Verifies a drag that offers no files is refused, and its drop is finished without taking it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Offer_WithoutFiles_IsRefused_AndItsDropIsFinished()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var peer = harness.Peer;
        var target = (nint)harness.Window.NativeHandle;

        peer.SendMessage(target, new(Enter, peer.Window, VersionFive, peer.Atom(PlainText), NoType, NoType));
        peer.SendMessage(target, new(Position, peer.Window, 0, 0, 0, 0));
        peer.SendMessage(target, new(Drop, peer.Window, 0, 0, 0, 0));

        await Assert.That(harness.PumpUntil(() => Statuses(harness).Count == 1 && Finished(harness).Count == 1)).IsTrue();
        await Assert.That(Statuses(harness)[0]).IsEqualTo(0L);
        await Assert.That(Finished(harness)[0]).IsEqualTo(0L);
        await Assert.That(harness.Drops.Count).IsEqualTo(0);
    }

    /// <summary>Verifies a position with no drag over the window is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Position_WithoutAnOffer_IsRefused()
    {
        using var harness = await X11WindowHarness.StartAsync();

        harness.Peer.SendMessage((nint)harness.Window.NativeHandle, new(Position, harness.Peer.Window, 0, 0, 0, 0));

        await Assert.That(harness.PumpUntil(() => Statuses(harness).Count == 1)).IsTrue();
        await Assert.That(Statuses(harness)[0]).IsEqualTo(0L);
    }

    /// <summary>Verifies a long list of types is read from the source window, and a list without files, a source without a list, or an old version is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Offer_OfManyTypes_IsReadFromTheSourceWindow()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var peer = harness.Peer;
        using var bare = new X11Peer(harness.Name);
        var target = (nint)harness.Window.NativeHandle;

        // The window reads the list when the enter arrives, so each offer is settled before the list changes.
        peer.SetOwnAtoms("XdndTypeList", [peer.Atom(PlainText), peer.Atom(UriList)]);
        peer.SendMessage(target, new(Enter, peer.Window, VersionFive | MoreTypes, NoType, NoType, NoType));
        peer.SendMessage(target, new(Position, peer.Window, 0, 0, 0, 0));
        await Assert.That(harness.PumpUntil(() => Statuses(harness).Count == 1)).IsTrue();
        peer.SendMessage(target, new(Enter, peer.Window, VersionThree | MoreTypes, NoType, NoType, NoType));
        peer.SendMessage(target, new(Position, peer.Window, 0, 0, 0, 0));
        await Assert.That(harness.PumpUntil(() => Statuses(harness).Count == 2)).IsTrue();
        peer.SetOwnAtoms("XdndTypeList", [peer.Atom(PlainText)]);
        peer.SendMessage(target, new(Enter, peer.Window, VersionFive | MoreTypes, NoType, NoType, NoType));
        peer.SendMessage(target, new(Position, peer.Window, 0, 0, 0, 0));
        await Assert.That(harness.PumpUntil(() => Statuses(harness).Count == 3)).IsTrue();
        bare.SendMessage(target, new(Enter, bare.Window, VersionFive | MoreTypes, NoType, NoType, NoType));
        bare.SendMessage(target, new(Position, bare.Window, 0, 0, 0, 0));
        var bareStatus = new List<PeerEvent>();
        await Assert.That(harness.PumpUntil(() => AddAll(bareStatus, bare.Drain()).Count > 0)).IsTrue();

        await Assert.That(Statuses(harness)[0]).IsEqualTo(Taken);
        await Assert.That(Statuses(harness)[1]).IsEqualTo(0L);
        await Assert.That(Statuses(harness)[2]).IsEqualTo(0L);
        await Assert.That(bareStatus[0].Flags).IsEqualTo(0L);
    }

    /// <summary>Verifies dropped files are asked for from the source and published as paths, and that the source is told the drop is finished.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Drop_OfFiles_PublishesThePaths()
    {
        using var harness = await X11WindowHarness.StartAsync();

        await DropAsync(harness, PeerSelectionMode.Text, "file:///tmp/one.txt\r\nfile:///tmp/two%20words.txt\r\n");

        await Assert.That(harness.Drops.Count).IsEqualTo(1);
        await Assert.That(harness.Drops[0]).IsEquivalentTo(["/tmp/one.txt", "/tmp/two words.txt"]);
        await Assert.That(Finished(harness)).IsEquivalentTo([Taken]);
    }

    /// <summary>Verifies a drop publishes nothing when the source refuses to give the files, or gives something that is not a list of files.</summary>
    /// <param name="mode">How the source answers.</param>
    /// <param name="text">What the source gives.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(PeerSelectionMode.Refuse, "")]
    [Arguments(PeerSelectionMode.Text, "just words")]
    [Arguments(PeerSelectionMode.Missing, "")]
    public async Task Drop_WithoutFiles_PublishesNothing(PeerSelectionMode mode, string text)
    {
        using var harness = await X11WindowHarness.StartAsync();

        await DropAsync(harness, mode, text);

        await Assert.That(harness.Drops.Count).IsEqualTo(0);
        await Assert.That(Finished(harness)).IsEquivalentTo([0L]);
    }

    /// <summary>Verifies the answer to a request for some other selection is not taken for a drop.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SelectionAnswer_ForAnotherSelection_IsNotADrop()
    {
        using var harness = await X11WindowHarness.StartAsync();

        harness.Peer.SendPlain((nint)harness.Window.NativeHandle, SelectionNotify);

        await Assert.That(harness.Flush()).IsTrue();
        await Assert.That(harness.Events.Count).IsEqualTo(1);
        await Assert.That(harness.Drops.Count).IsEqualTo(0);
    }

    /// <summary>Adds events to a list.</summary>
    /// <param name="list">The list that receives the events.</param>
    /// <param name="events">The events to add.</param>
    /// <returns>The same list, with the events added.</returns>
    private static List<PeerEvent> AddAll(List<PeerEvent> list, List<PeerEvent> events)
    {
        list.AddRange(events);
        return list;
    }

    /// <summary>Gets the flags of the status replies the peer received, oldest first.</summary>
    /// <param name="harness">The harness.</param>
    /// <returns>The flags.</returns>
    private static List<long> Statuses(X11WindowHarness harness) => Replies(harness, "XdndStatus");

    /// <summary>Gets the flags of the finished replies the peer received, oldest first.</summary>
    /// <param name="harness">The harness.</param>
    /// <returns>The flags.</returns>
    private static List<long> Finished(X11WindowHarness harness) => Replies(harness, "XdndFinished");

    /// <summary>Gets the flags of the replies of one type the peer received.</summary>
    /// <param name="harness">The harness.</param>
    /// <param name="type">The name of the reply type.</param>
    /// <returns>The flags, oldest first.</returns>
    private static List<long> Replies(X11WindowHarness harness, string type)
    {
        var atom = harness.Peer.Atom(type);
        return [.. harness.PeerEvents.Where(found => found.MessageType == atom).Select(static found => found.Flags)];
    }

    /// <summary>Drags files over the window and drops them, with the source answering the way a mode says.</summary>
    /// <param name="harness">The harness.</param>
    /// <param name="mode">How the source answers the request for the files.</param>
    /// <param name="text">What the source gives.</param>
    /// <returns>A task that finishes when the window has dealt with the drop.</returns>
    private static async Task DropAsync(X11WindowHarness harness, PeerSelectionMode mode, string text)
    {
        var peer = harness.Peer;
        var target = (nint)harness.Window.NativeHandle;
        peer.OwnSelection(DragSelection);
        peer.SendMessage(target, new(Enter, peer.Window, VersionFive, peer.Atom(UriList), NoType, NoType));
        peer.SendMessage(target, new(Position, peer.Window, 0, 0, 0, 0));
        peer.SendMessage(target, new(Drop, peer.Window, 0, 0, 0, 0));

        var settled = await PumpWhileServingAsync(harness, mode, text);
        harness.Pump();
        await Assert.That(settled).IsTrue();
    }

    /// <summary>Pumps the window while the peer answers requests for its selection on its own thread.</summary>
    /// <param name="harness">The harness.</param>
    /// <param name="mode">How the peer answers.</param>
    /// <param name="text">What the peer gives.</param>
    /// <returns><see langword="true"/> when the window replied to the drop.</returns>
    private static async Task<bool> PumpWhileServingAsync(X11WindowHarness harness, PeerSelectionMode mode, string text)
    {
        using var stop = new CancellationTokenSource();
        var serving = X11PeerServer.ServeAsync(harness.Peer, mode, text, stop.Token);
        var settled = harness.PumpWindowUntil(() => harness.Peer.StashedCount >= StatusAndFinished);
        await stop.CancelAsync();
        await serving;
        return settled;
    }
}
