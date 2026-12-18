// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Text;
using CsCheck;
using HyperPresentation.Platform.Linux;
using HyperPresentation.Platform.Linux.X11;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;
using LinuxNative = HyperPresentation.Platform.Linux.X11.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Drives the drag, clipboard, drop, window state and property code with whatever another program on the X server could send: ids of
/// windows that are gone, atoms nobody made, steps out of order and values at their limits. No call may fail, and each keeps its own rule.
/// </summary>
public sealed class X11ProtocolFuzzTests
{
    /// <summary>The side of the window that takes drags.</summary>
    private const int TargetSide = 100;

    /// <summary>Where the window the drag starts from sits, clear of the one that takes drags.</summary>
    private const int SourcePlace = 300;

    /// <summary>The atom a window that takes drags carries.</summary>
    private const string AwareAtom = "XdndAware";

    /// <summary>Where the nested windows that take no drags are.</summary>
    private const int NestPlace = 500;

    /// <summary>More windows inside one another than a drag looks through.</summary>
    private const int NestDepth = 17;

    /// <summary>The most steps in one case.</summary>
    private const int MostSteps = 24;

    /// <summary>The range of numbers picks are made from.</summary>
    private const int Choices = 1_000;

    /// <summary>The farthest a pointer is moved.</summary>
    private const int Far = 500;

    /// <summary>The predefined atom of the type that lists atoms.</summary>
    private const nint AtomType = 4;

    /// <summary>The bits of each element of a property of atoms.</summary>
    private const int ThirtyTwoBits = 32;

    /// <summary>The bits of each element of a property of bytes.</summary>
    private const int EightBits = 8;

    /// <summary>The wish to take a window out of the server's defaults.</summary>
    private const int Replace = 0;

    /// <summary>The version of the drag and drop protocol a window that takes drags declares.</summary>
    private const long XdndVersion = 5;

    /// <summary>Splits cases into two.</summary>
    private const int Halves = 2;

    /// <summary>What a drag does in one step.</summary>
    private enum DragStep
    {
        /// <summary>Starts a drag.</summary>
        Start = 0,

        /// <summary>Moves the pointer.</summary>
        Move = 1,

        /// <summary>Lets go of the button.</summary>
        Release = 2,

        /// <summary>Answers that the drop is taken or not.</summary>
        Status = 3,

        /// <summary>Answers that the drop is done.</summary>
        Finished = 4,

        /// <summary>Asks for the dragged data.</summary>
        Ask = 5,
    }

    /// <summary>
    /// A drag is active from a successful start until it is let go over a window that did not accept it, or the window it was dropped on
    /// says it is done, whatever order the steps come in and whoever answers.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OutgoingDrag_FollowsTheProtocol_WhateverTheOtherWindowSays()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var peer = harness.Peer;
        var atoms = DropAtoms(peer);
        var source = Mapped(peer, peer.Root, SourcePlace, 1);
        var target = Mapped(peer, peer.Root, 0, TargetSide);
        var frame = Mapped(peer, target, 0, TargetSide);
        peer.SetAtoms(target, AwareAtom, [XdndVersion]);
        var steps = Gen.Select(Gen.Enum<DragStep>(), Gen.Int[-Far, Far], Gen.Int[-Far, Far], Gen.Int[0, Choices], static (kind, x, y, pick) => new Drag(kind, x, y, pick))
            .Array[1, MostSteps];

        steps.Sample(
            run =>
            {
                var drag = new X11OutgoingDrag(peer.Display, source, peer.Root, atoms);
                var model = new DragModel(false, false, false, false);
                foreach (var step in run)
                {
                    model = Apply(drag, model, step, peer, new(source, target, atoms));
                    if (drag.IsActive != model.Active)
                    {
                        return false;
                    }
                }

                // The pointer is let go of for the next case.
                _ = LinuxNative.XUngrabPointer(peer.Display, 0);
                _ = peer.Drain();
                return true;
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);
        _ = frame;
    }

    /// <summary>A drag the target takes stays active until the target says it is done, wherever over the target it is let go.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OutgoingDrag_ATakenDrop_EndsWhenTheTargetFinishes()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var peer = harness.Peer;
        var atoms = DropAtoms(peer);
        var source = Mapped(peer, peer.Root, SourcePlace, 1);
        var target = Mapped(peer, peer.Root, 0, TargetSide);
        peer.SetAtoms(target, AwareAtom, [XdndVersion]);

        // Windows nested deeper than a drag looks, none of which takes drags.
        var nested = Mapped(peer, peer.Root, NestPlace, TargetSide);
        for (var i = 0; i < NestDepth; i++)
        {
            nested = Mapped(peer, nested, 0, TargetSide);
        }

        Gen.Select(Gen.Int[1, TargetSide - 1], Gen.Int[1, TargetSide - 1], static (x, y) => new Point(x, y))
            .Sample(
                spot =>
                {
                    var drag = new X11OutgoingDrag(peer.Display, source, peer.Root, atoms);
                    var started = drag.Start(SelectionPayload.Files(["/a"])) && drag.Undropped is not null;
                    drag.Move(spot.X, spot.Y);
                    var stranger = Reply(drag, source, atoms.Status, source);
                    var accepted = Reply(drag, source, atoms.Status, target);
                    var foreign = !drag.TryAnswer(new(peer.Window, atoms.Data, atoms.UriList, atoms.Data, 0));
                    drag.Move(NestPlace + spot.X, NestPlace + spot.Y);
                    drag.Move(spot.X, spot.Y);
                    _ = Reply(drag, source, atoms.Status, target);
                    drag.Release();
                    var waiting = drag.IsActive && drag.Undropped is null;
                    var finished = Reply(drag, source, atoms.Finished, target);
                    var sound = started && stranger && accepted && foreign && waiting && finished && !drag.IsActive && drag.Sends.Count == 0;
                    _ = LinuxNative.XUngrabPointer(peer.Display, 0);
                    _ = peer.Drain();
                    return sound;
                },
                iter: FuzzCounts.CostlyIterations,
                threads: 1);
    }

    /// <summary>A press asks a real connection where the pointer is, takes it and starts the drag again, unless it cannot be taken.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PressCalls_WorkOnARealWindow()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var peer = harness.Peer;
        var atoms = DropAtoms(peer);
        var window = Mapped(peer, peer.Root, SourcePlace, TargetSide);
        var drag = new X11OutgoingDrag(peer.Display, window, peer.Root, atoms);
        var calls = X11PressCalls.Of(peer.Display, window, drag);
        var unmapped = new X11OutgoingDrag(peer.Display, peer.Window, peer.Root, atoms);

        var held = calls.Query().Mask;
        var grabbed = calls.Grab();
        calls.Ungrab();
        calls.Drag(SelectionPayload.Files(["/a"]), 1, 1);
        var started = drag.IsActive;
        calls.Ungrab();
        X11PressCalls.Of(peer.Display, peer.Window, unmapped).Drag(SelectionPayload.Files(["/a"]), 1, 1);
        _ = peer.Drain();

        await Assert.That(held).IsEqualTo(0U);
        await Assert.That(grabbed).IsTrue();
        await Assert.That(started).IsTrue();
        await Assert.That(unmapped.IsActive).IsFalse();
    }

    /// <summary>A window that is not mapped cannot take the pointer, so no drag starts.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OutgoingDrag_DoesNotStart_WhenThePointerCannotBeTaken()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var peer = harness.Peer;
        var drag = new X11OutgoingDrag(peer.Display, peer.Window, peer.Root, DropAtoms(peer));
        FuzzValues.Text.Sample(
            text => !drag.Start(SelectionPayload.Text(text ?? string.Empty)) && !drag.IsActive,
            iter: FuzzCounts.CostlyIterations,
            threads: 1);
    }

    /// <summary>The clipboard gives back the text, the files and the bytes it was given for as long as this window owns it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Clipboard_KeepsWhatItWasGiven_AndSurvivesStrangers()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var peer = harness.Peer;
        var atoms = new X11ClipboardAtoms(peer.Atom("CLIPBOARD"), peer.Atom("TARGETS"), peer.Atom("UTF8_STRING"), peer.Atom("HYPERPRESENTATION_PASTE"));
        var steps = Gen.Select(Gen.Int[0, Choices], FuzzValues.Text, Gen.Long, static (pick, text, id) => new Paste(pick, text ?? string.Empty, id));

        steps.Sample(
            step =>
            {
                var clipboard = new X11Clipboard(peer.Display, peer.Window, atoms);
                clipboard.SetText(step.Text);

                // A request from a window that does not exist, for kinds nobody made, is refused quietly by the server.
                var stranger = new X11SelectionRequest(step.Id, atoms.Clipboard, step.Pick % Halves == 0 ? atoms.Targets : step.Id, step.Id, 0);
                clipboard.Answer(in stranger);
                _ = clipboard.Continue((nint)step.Id, (nint)step.Pick);
                var expected = Encoding.UTF8.GetString(Encoding.UTF8.GetBytes(step.Text));
                var kept = clipboard.GetText() == expected && clipboard.Read("UTF8_STRING") is not null && clipboard.Read("image/png") is null && clipboard.GetFiles() is null;

                clipboard.SetPayload(SelectionPayload.Files([$"/{step.Pick}/{step.Text.Replace('\0', '_').Replace('/', '_')}x"]));
                var files = clipboard.GetFiles();
                clipboard.Clear();
                return kept && files is { Length: 1 } && X11Clipboard.SelectionClearType != X11Clipboard.SelectionRequestType;
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);
    }

    /// <summary>Data larger than one request is handed over in pieces that add up to what was written, and asking for another property does nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IncrementalSends_HandOverEveryByte()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var peer = harness.Peer;
        var property = peer.Atom("HYPERPRESENTATION_PIECES");
        var sizes = Gen.Select(Gen.Int[0, 3], Gen.Int[-2, 2], static (pieces, extra) => new Size(pieces, extra));

        sizes.Sample(
            size =>
            {
                var sends = new X11IncrementalSends(peer.Display, peer.Window);
                var length = Math.Max(0, (size.Pieces * sends.PieceBytes) + size.Extra);
                sends.Write(peer.Window, property, property, new byte[length]);
                var started = sends.Count == (length > sends.PieceBytes ? 1 : 0) && !sends.Continue(peer.Window, property + 1);
                var given = 0;
                while (sends.Count > 0)
                {
                    given += sends.PieceBytes;
                    if (!sends.Continue(peer.Window, property) || given > length + (Halves * sends.PieceBytes))
                    {
                        return false;
                    }
                }

                _ = peer.Drain();
                return started && !sends.Continue(peer.Window, property);
            },
            iter: MostSteps,
            threads: 1);
    }

    /// <summary>Whatever a program sends as a step of a drop, the window keeps an offer only from a drag that entered and has not left or finished.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Drops_KeepAnOffer_OnlyBetweenEnterAndItsEnd()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var peer = harness.Peer;
        var atoms = DropAtoms(peer);
        var window = peer.Window;
        X11Drops.Declare(peer.Display, window, in atoms);
        var sources = Gen.OneOf(Gen.Const((long)window), Gen.Const(0L), Gen.Long, Gen.Const(1L << 28));
        var types = Gen.OneOf(Gen.Const(0L), Gen.Const(atoms.UriList), Gen.Const(atoms.CopyAction), Gen.Long);
        var messages = Gen.Select(
            Gen.Int[-1, (int)X11DropMessageKind.Converted + 1],
            sources,
            Gen.Select(Gen.Long, types, types, static (flags, first, second) => new Listed(flags, first, second)),
            Gen.OneOf(Gen.Const(atoms.Selection), Gen.Long),
            Gen.OneOf(Gen.Const(0L), Gen.Const(atoms.Data), Gen.Long),
            static (kind, source, listed, selection, property) =>
                new X11DropMessage((X11DropMessageKind)kind, source, listed.Flags, listed.First, listed.Second, 0, -1, int.MaxValue, 0, selection, property));

        messages.Array[1, MostSteps].Sample(
            run =>
            {
                var offer = X11DropOffer.None;
                foreach (var message in run)
                {
                    var before = offer;
                    var handled = X11Drops.Handle(peer.Display, window, in atoms, ref offer, in message, out var files);
                    var ours = message.Kind != X11DropMessageKind.Converted || message.Selection == atoms.Selection;
                    var known = Enum.IsDefined(message.Kind) && ours;
                    var listsFiles = message.FirstType == atoms.UriList || message.SecondType == atoms.UriList;
                    if (handled != known || files.Length > 0
                        || (message.Kind == X11DropMessageKind.Enter && (offer.Source != message.Source || (listsFiles && !offer.Accepts)))
                        || (message.Kind == X11DropMessageKind.Leave && offer != X11DropOffer.None)
                        || (message.Kind == X11DropMessageKind.Drop && offer != (before.Accepts ? before : X11DropOffer.None))
                        || (!known && offer != before))
                    {
                        return false;
                    }
                }

                _ = peer.Drain();
                return X11Drops.ClientMessageType != X11Drops.SelectionNotifyType;
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);
    }

    /// <summary>A list of files another program wrote comes through as the paths of the files it names, and any other bytes come to no crash.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Drops_ReadWhateverTheSourceWrote()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var peer = harness.Peer;
        var atoms = DropAtoms(peer);
        var window = peer.Window;
        var line = Gen.OneOf(
            Gen.Const("file:///a%20b"),
            Gen.Const("file://[::"),
            Gen.Const("file://host/x"),
            Gen.Const("file:///%00"),
            Gen.Const("#"),
            Gen.String.Select(static text => $"file:{text}"));
        var written = Gen.Select(line.Array[0, 4], Gen.Byte.Array[0, 8], static (lines, tail) => (byte[])[.. Encoding.UTF8.GetBytes(string.Join("\r\n", lines)), .. tail]);

        written.Sample(
            bytes =>
            {
                _ = LinuxNative.XChangeProperty(peer.Display, window, (nint)atoms.Data, (nint)atoms.UriList, EightBits, Replace, bytes, bytes.Length);
                var offer = new X11DropOffer(window, true);
                var message = new X11DropMessage(X11DropMessageKind.Converted, 0, 0, 0, 0, 0, 0, 0, 0, atoms.Selection, atoms.Data);
                var handled = X11Drops.Handle(peer.Display, window, in atoms, ref offer, in message, new(peer.Display, window), out var files);
                _ = peer.Drain();
                return handled && offer == X11DropOffer.None && files.SequenceEqual(FileUris.PathsOf(Encoding.UTF8.GetString(bytes)));
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);
    }

    /// <summary>A window has both states, or counts as maximised or full screen, exactly when its state property lists them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WindowState_IsWhatThePropertyLists()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var peer = harness.Peer;
        var atoms = new X11StateAtoms(
            peer.Atom("_NET_WM_STATE"),
            peer.Atom("_NET_WM_STATE_MAXIMIZED_HORZ"),
            peer.Atom("_NET_WM_STATE_MAXIMIZED_VERT"),
            peer.Atom("_NET_WM_STATE_FULLSCREEN"),
            peer.Atom("_NET_ACTIVE_WINDOW"),
            peer.Atom("_NET_WM_STATE_HIDDEN"));
        long[] states = [atoms.MaximizedHorizontal, atoms.MaximizedVertical, atoms.FullScreen, atoms.Hidden, 1, -1];
        var window = peer.Window;

        Gen.Int[0, states.Length - 1].Array[0, MostSteps].Sample(
            picks =>
            {
                var listed = Array.ConvertAll(picks, pick => states[pick]);
                peer.SetAtoms(window, "_NET_WM_STATE", listed);
                var maximized = listed.Contains(atoms.MaximizedHorizontal) && listed.Contains(atoms.MaximizedVertical);
                var read = X11WindowState.Read(peer.Display, window, in atoms);
                X11WindowState.Activate(peer.Display, peer.Root, window, (nint)atoms.ActiveWindow);
                X11WindowState.Change(peer.Display, peer.Root, window, (nint)atoms.State, (nint)atoms.FullScreen, picks.Length % Halves == 0);
                _ = peer.Drain();
                return X11WindowState.HasBoth(peer.Display, window, (nint)atoms.State, (nint)atoms.MaximizedHorizontal, (nint)atoms.MaximizedVertical) == maximized
                    && ((read & Windowing.Windows.WindowStates.Maximized) != 0) == maximized
                    && ((read & Windowing.Windows.WindowStates.FullScreen) != 0) == listed.Contains(atoms.FullScreen)
                    && ((read & Windowing.Windows.WindowStates.Hidden) != 0) == listed.Contains(atoms.Hidden)
                    && X11WindowState.Read(peer.Display, (nint)int.MaxValue, in atoms) == Windowing.Windows.WindowStates.None;
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);
    }

    /// <summary>A property reads back with its format, its type and every element, and a window or atom that does not exist reads as none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Property_ReadsBackWhatWasWritten()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var peer = harness.Peer;
        var property = peer.Atom("HYPERPRESENTATION_VALUE");
        var window = peer.Window;

        // Xlib passes each value of a 32 bit property as a C long and sends its low 32 bits.
        Gen.Select(Gen.Int.Select(static value => (long)value).Array[0, MostSteps], Gen.Long, static (values, stranger) => new Written(values, stranger)).Sample(
            written =>
            {
                _ = LinuxNative.XChangeProperty(peer.Display, window, property, AtomType, ThirtyTwoBits, Replace, MemoryMarshal.AsBytes(written.Values.AsSpan()), written.Values.Length);
                var read = X11Property.Read(peer.Display, window, property, MostSteps * Halves, true, 0);
                var gone = X11Property.Read(peer.Display, (nint)written.Stranger, property, 1, false, 0);
                var missing = X11Property.Read(peer.Display, window, property, 1, false, 0);
                var equal = read is { Format: ThirtyTwoBits } value && value.Type == AtomType && MemoryMarshal.Cast<nint, long>(value.Longs).SequenceEqual(written.Values);
                return (written.Values.Length == 0 || equal) && gone is null && missing is null && !X11Property.Succeeded(1, 1) && X11Property.Succeeded(0, 1);
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);
    }

    /// <summary>Only a missing window is expected; every other error is read with the codes and ids it carries.</summary>
    [Test]
    public void ServerError_IsExpectedOnlyForAWindowThatIsGone() =>
        Gen.Select(Gen.Byte, Gen.Byte, Gen.Byte, Gen.ULong, Gen.ULong, static (error, request, minor, resource, serial) => new X11ServerError(error, request, minor, resource, serial))
            .Sample(
                static error => X11ErrorHandler.IsExpected(in error) == (error.ErrorCode == X11ErrorHandler.BadWindow)
                    && (error with { Serial = error.Serial }) == error
                    && X11ErrorHandler.ErrorEventSize > 0 && X11ErrorHandler.RegistrationTag != X11ErrorHandler.PreviousContext,
                iter: FuzzCounts.Iterations);

    /// <summary>The atoms, ids, messages and requests of the protocols hold what they are made with, whatever the numbers.</summary>
    [Test]
    public void ProtocolValues_KeepEveryNumber() =>
        Gen.Long.Array[13].Sample(
            static v =>
            {
                var drop = new X11DropAtoms(v[0], v[1], v[2], v[3], v[4], v[5], v[6], v[7], v[8], v[9], v[10], v[11]);
                var clipboard = new X11ClipboardAtoms(v[0], v[1], v[2], v[3]);
                var states = new X11StateAtoms(v[0], v[1], v[2], v[3], v[4], v[5]);
                var ids = new X11Ids(v[0], v[1], v[2], v[3]);
                var reply = new X11DropReply(v[0], v[1], v[2], v[3]);
                var request = new X11SelectionRequest(v[0], v[1], v[2], v[3], v[4]);
                var offer = new X11DropOffer(v[0], (v[1] & 1) != 0);
                var message = new X11DropMessage((X11DropMessageKind)(int)v[12], v[1], v[2], v[3], v[4], v[5], (int)v[6], (int)v[7], v[8], v[9], v[10]);
                return drop.Data == v[11] && clipboard.Paste == v[3] && states.ActiveWindow == v[4] && ids.CloseAtom == v[3] && reply.Action == v[3]
                    && request.Time == v[4] && offer.Source == v[0] && message.Property == v[10] && drop == drop with { } && message.GetHashCode() == (message with { }).GetHashCode();
            },
            iter: FuzzCounts.Iterations);

    /// <summary>An input method takes any focus change and any spot without failing, and refuses a spot once it is closed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task InputMethod_TakesAnyFocusAndSpot()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var peer = harness.Peer;

        Gen.Select(Gen.Bool, FuzzValues.Int, FuzzValues.Int, static (focused, x, y) => new Spot(focused, x, y)).Array[0, MostSteps].Sample(
            run =>
            {
                var method = new X11InputMethod(peer.Display, peer.Window);
                using var composing = method.Compositions.SubscribeSafe(static _ => { });
                foreach (var spot in run)
                {
                    method.SetFocus(spot.Focused);
                    _ = method.SetSpot(spot.X, spot.Y);
                    method.PublishComposition();
                }

                var drawsOnlyWhenOpen = method.IsOpen || !method.DrawsInWindow;
                method.Dispose();
                return drawsOnlyWhenOpen && !method.SetSpot(0, 0);
            },
            iter: MostSteps,
            threads: 1);
    }

    /// <summary>Makes a mapped window.</summary>
    /// <param name="peer">The connection.</param>
    /// <param name="parent">The window it is put in.</param>
    /// <param name="place">Its left and top.</param>
    /// <param name="side">Its width and height.</param>
    /// <returns>The window.</returns>
    private static nint Mapped(X11Peer peer, nint parent, int place, int side)
    {
        var window = LinuxNative.XCreateSimpleWindow(peer.Display, parent, place, place, (uint)side, (uint)side, 0, 0, 0);
        _ = LinuxNative.XMapWindow(peer.Display, window);
        _ = LinuxNative.XFlush(peer.Display);
        return window;
    }

    /// <summary>Gives the drag a status or finished message that says the drop is taken.</summary>
    /// <param name="drag">The drag.</param>
    /// <param name="source">The window the drag starts from.</param>
    /// <param name="type">The message.</param>
    /// <param name="from">The window it says it is from.</param>
    /// <returns><see langword="true"/> when the drag took the message.</returns>
    private static bool Reply(X11OutgoingDrag drag, nint source, long type, long from)
    {
        Span<byte> raw = stackalloc byte[X11EventBytes.XEventSize];
        ReadOnlySpan<long> values = [from, 1, 0, 0, 0];
        X11EventBytes.WriteClientMessage(raw, source, type, values);
        return drag.TryHandle(raw);
    }

    /// <summary>Interns the atoms of the drag and drop protocol.</summary>
    /// <param name="peer">The connection.</param>
    /// <returns>The atoms.</returns>
    private static X11DropAtoms DropAtoms(X11Peer peer) =>
        new(
            peer.Atom(AwareAtom),
            peer.Atom("XdndEnter"),
            peer.Atom("XdndPosition"),
            peer.Atom("XdndStatus"),
            peer.Atom("XdndLeave"),
            peer.Atom("XdndDrop"),
            peer.Atom("XdndFinished"),
            peer.Atom("XdndTypeList"),
            peer.Atom("XdndSelection"),
            peer.Atom("XdndActionCopy"),
            peer.Atom("text/uri-list"),
            peer.Atom("HYPERPRESENTATION_DROP"));

    /// <summary>Makes one step of the drag and says what the drag should then be.</summary>
    /// <param name="drag">The drag.</param>
    /// <param name="model">What the drag was.</param>
    /// <param name="step">The step.</param>
    /// <param name="peer">The connection.</param>
    /// <param name="ends">The windows and atoms of the case.</param>
    /// <returns>What the drag should now be.</returns>
    private static DragModel Apply(X11OutgoingDrag drag, DragModel model, Drag step, X11Peer peer, Ends ends) =>
        step.Kind switch
        {
            DragStep.Start => Started(drag, model),
            DragStep.Move => Moved(drag, model, step),
            DragStep.Release => Released(drag, model),
            DragStep.Ask => Asked(drag, model, step, peer, ends),
            _ => Answer(drag, model, step, ends),
        };

    /// <summary>Starts a drag, which is refused while one is under way.</summary>
    /// <param name="drag">The drag.</param>
    /// <param name="model">What the drag was.</param>
    /// <returns>What the drag should now be.</returns>
    private static DragModel Started(X11OutgoingDrag drag, DragModel model)
    {
        var started = drag.Start(SelectionPayload.Files(["/a", "/b c"]));
        if (started == model.Active)
        {
            // A wrong answer is reported as a model that cannot match.
            return model with { Active = !drag.IsActive };
        }

        return model.Active ? model : new(true, false, false, false);
    }

    /// <summary>Moves the pointer, which follows the window under it until the drop.</summary>
    /// <param name="drag">The drag.</param>
    /// <param name="model">What the drag was.</param>
    /// <param name="step">The step.</param>
    /// <returns>What the drag should now be.</returns>
    private static DragModel Moved(X11OutgoingDrag drag, DragModel model, Drag step)
    {
        drag.Move(step.X, step.Y);
        if (!model.Active || model.Dropped)
        {
            return model;
        }

        var over = step.X is >= 0 and < TargetSide && step.Y is >= 0 and < TargetSide;
        return model with { Over = over, Accepted = over == model.Over && model.Accepted };
    }

    /// <summary>Lets go of the button.</summary>
    /// <param name="drag">The drag.</param>
    /// <param name="model">What the drag was.</param>
    /// <returns>What the drag should now be.</returns>
    private static DragModel Released(X11OutgoingDrag drag, DragModel model)
    {
        drag.Release();
        if (!model.Active || model.Dropped)
        {
            return model;
        }

        return model is { Over: true, Accepted: true } ? model with { Dropped = true } : new(false, false, false, false);
    }

    /// <summary>Asks for the dragged data, or for another selection.</summary>
    /// <param name="drag">The drag.</param>
    /// <param name="model">What the drag was.</param>
    /// <param name="step">The step.</param>
    /// <param name="peer">The connection.</param>
    /// <param name="ends">The windows and atoms of the case.</param>
    /// <returns>What the drag should now be.</returns>
    private static DragModel Asked(X11OutgoingDrag drag, DragModel model, Drag step, X11Peer peer, Ends ends)
    {
        var ours = step.Pick % Halves == 0;
        var request = new X11SelectionRequest(peer.Window, ours ? ends.Atoms.Selection : ends.Atoms.Data, ends.Atoms.UriList, ends.Atoms.Data, 0);
        return drag.TryAnswer(in request) == ours ? model : model with { Active = !drag.IsActive };
    }

    /// <summary>Sends the drag an answer of the window dragged over, or of a stranger.</summary>
    /// <param name="drag">The drag.</param>
    /// <param name="model">What the drag was.</param>
    /// <param name="step">The step.</param>
    /// <param name="ends">The windows and atoms of the case.</param>
    /// <returns>What the drag should now be.</returns>
    private static DragModel Answer(X11OutgoingDrag drag, DragModel model, Drag step, Ends ends)
    {
        var fromTarget = step.X >= 0;
        var accepts = (step.Pick & 1) != 0;
        var type = step.Kind == DragStep.Status ? ends.Atoms.Status : ends.Atoms.Finished;
        Span<byte> raw = stackalloc byte[X11EventBytes.XEventSize];
        ReadOnlySpan<long> values = [fromTarget ? ends.Target : step.Pick + 1, accepts ? 1 : 0, 0, 0, 0];
        X11EventBytes.WriteClientMessage(raw, ends.Source, type, values);
        var handled = drag.TryHandle(raw);
        if (handled != model.Active || drag.TryHandle(raw[..1]))
        {
            return model with { Active = !drag.IsActive };
        }

        // A drag over nothing has no target, so an answer is never its own.
        if (!model.Active || !fromTarget || !model.Over)
        {
            return model;
        }

        return step.Kind == DragStep.Status ? model with { Accepted = accepts } : new(false, false, false, false);
    }

    /// <summary>One step of a drag.</summary>
    /// <param name="Kind">What happens.</param>
    /// <param name="X">Where the pointer is from the left.</param>
    /// <param name="Y">Where the pointer is from the top.</param>
    /// <param name="Pick">Chooses the details.</param>
    private sealed record Drag(DragStep Kind, int X, int Y, int Pick);

    /// <summary>What a drag should be.</summary>
    /// <param name="Active">Whether it is under way.</param>
    /// <param name="Over">Whether it is over the window that takes drags.</param>
    /// <param name="Accepted">Whether that window said it takes the drop.</param>
    /// <param name="Dropped">Whether it was let go there.</param>
    private sealed record DragModel(bool Active, bool Over, bool Accepted, bool Dropped);

    /// <summary>The windows and atoms of a drag.</summary>
    /// <param name="Source">The window the drag starts from.</param>
    /// <param name="Target">The window that takes drags.</param>
    /// <param name="Atoms">The atoms.</param>
    private sealed record Ends(long Source, long Target, X11DropAtoms Atoms);

    /// <summary>A request on the clipboard.</summary>
    /// <param name="Pick">Chooses the details.</param>
    /// <param name="Text">The text copied.</param>
    /// <param name="Id">A number another program names.</param>
    private sealed record Paste(int Pick, string Text, long Id);

    /// <summary>A length near a number of pieces.</summary>
    /// <param name="Pieces">The pieces.</param>
    /// <param name="Extra">The bytes more or less.</param>
    private sealed record Size(int Pieces, int Extra);

    /// <summary>The types an enter step lists.</summary>
    /// <param name="Flags">The flags.</param>
    /// <param name="First">The first type.</param>
    /// <param name="Second">The second type.</param>
    private sealed record Listed(long Flags, long First, long Second);

    /// <summary>A property written.</summary>
    /// <param name="Values">Its values.</param>
    /// <param name="Stranger">A window that does not exist.</param>
    private sealed record Written(long[] Values, long Stranger);

    /// <summary>A place over the target.</summary>
    /// <param name="X">From the left.</param>
    /// <param name="Y">From the top.</param>
    private sealed record Point(int X, int Y);

    /// <summary>A focus change and a spot.</summary>
    /// <param name="Focused">Whether the window has the focus.</param>
    /// <param name="X">From the left.</param>
    /// <param name="Y">From the top.</param>
    private sealed record Spot(bool Focused, int X, int Y);
}
