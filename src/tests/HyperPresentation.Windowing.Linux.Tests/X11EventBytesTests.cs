// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using CsCheck;
using HyperPresentation.Platform.Linux.X11;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks that the raw bytes of selection requests and drag and drop steps are read into typed values, and the replies are written back as Xlib lays them out.</summary>
public sealed class X11EventBytesTests
{
    /// <summary>The size of an XEvent union in bytes.</summary>
    private const int XEventSize = 192;

    /// <summary>The XEvent type of a selection request.</summary>
    private const int SelectionRequestType = 30;

    /// <summary>The XEvent type of a client message.</summary>
    private const int ClientMessageType = 33;

    /// <summary>The XEvent type of a selection answer.</summary>
    private const int SelectionNotifyType = 31;

    /// <summary>The offset of the requestor in a selection request.</summary>
    private const int RequestorOffset = 40;

    /// <summary>The offset of the selection in a selection request.</summary>
    private const int RequestSelectionOffset = 48;

    /// <summary>The offset of the target in a selection request.</summary>
    private const int RequestTargetOffset = 56;

    /// <summary>The offset of the property in a selection request.</summary>
    private const int RequestPropertyOffset = 64;

    /// <summary>The offset of the time in a selection request.</summary>
    private const int RequestTimeOffset = 72;

    /// <summary>The offset of the window in a client message.</summary>
    private const int WindowOffset = 32;

    /// <summary>The offset of the message type in a client message.</summary>
    private const int MessageTypeOffset = 40;

    /// <summary>The offset of the first value in a client message.</summary>
    private const int DataOffset = 56;

    /// <summary>The offset of the selection in a selection answer.</summary>
    private const int NotifySelectionOffset = 40;

    /// <summary>The offset of the property in a selection answer.</summary>
    private const int NotifyPropertyOffset = 56;

    /// <summary>The largest value one 16 bit half of a packed position holds.</summary>
    private const int HalfMax = 0xFFFF;

    /// <summary>The shift that packs the left position above the top position.</summary>
    private const int PackShift = 16;

    /// <summary>The shift that finds the protocol version in the flags of an enter step.</summary>
    private const int VersionShift = 24;

    /// <summary>The window of the application that asks for a selection.</summary>
    private const long RequestorWindow = 101;

    /// <summary>The selection asked for.</summary>
    private const long SelectionAtom = 102;

    /// <summary>The format asked for.</summary>
    private const long TargetAtom = 103;

    /// <summary>The property to fill.</summary>
    private const long PropertyAtom = 104;

    /// <summary>The time of the request.</summary>
    private const long RequestTime = 105;

    /// <summary>The window a drag came from.</summary>
    private const long SourceWindow = 5;

    /// <summary>The window that replies to a drag.</summary>
    private const long ReplyWindow = 6;

    /// <summary>The window a reply is sent to.</summary>
    private const long ReplyTarget = 7;

    /// <summary>The time of a drop.</summary>
    private const long DropTime = 99;

    /// <summary>The atom of a message type that is no step of the protocol.</summary>
    private const long UnknownAtom = 1000;

    /// <summary>The atom of the status reply.</summary>
    private const long StatusAtom = 4;

    /// <summary>The atom of the action a reply names.</summary>
    private const long ActionAtom = 10;

    /// <summary>The atom of the list of files.</summary>
    private const long UriListAtom = 11;

    /// <summary>The atom of the selection a drag is asked for its data from.</summary>
    private const long DragSelectionAtom = 9;

    /// <summary>The atom of the property the dragged data arrives in.</summary>
    private const long DataAtom = 12;

    /// <summary>The place of the action in the values of a reply.</summary>
    private const int ActionValue = 4;

    /// <summary>The place of the third value in a client message.</summary>
    private const int ThirdValue = 2;

    /// <summary>The place of the fourth value in a client message.</summary>
    private const int FourthValue = 3;

    /// <summary>The atoms of the protocol, each a different small number.</summary>
    private static readonly X11DropAtoms Atoms = new(1, 2, 3, StatusAtom, 5, 6, 7, 8, DragSelectionAtom, ActionAtom, UriListAtom, DataAtom);

    /// <summary>Verifies a selection request is read from the offsets Xlib uses.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryReadSelectionRequest_ReadsEachField()
    {
        var raw = new byte[XEventSize];
        MemoryMarshal.Write(raw, SelectionRequestType);
        MemoryMarshal.Write(raw.AsSpan(RequestorOffset), RequestorWindow);
        MemoryMarshal.Write(raw.AsSpan(RequestSelectionOffset), SelectionAtom);
        MemoryMarshal.Write(raw.AsSpan(RequestTargetOffset), TargetAtom);
        MemoryMarshal.Write(raw.AsSpan(RequestPropertyOffset), PropertyAtom);
        MemoryMarshal.Write(raw.AsSpan(RequestTimeOffset), RequestTime);

        var read = X11EventBytes.TryReadSelectionRequest(raw, out var request);

        await Assert.That(read).IsTrue();
        await Assert.That(request).IsEqualTo(new(RequestorWindow, SelectionAtom, TargetAtom, PropertyAtom, RequestTime));
    }

    /// <summary>Verifies bytes too short to hold an event are refused for both readers.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TooShortBytes_AreRefused()
    {
        var raw = new byte[XEventSize - 1];

        await Assert.That(X11EventBytes.TryReadSelectionRequest(raw, out _)).IsFalse();
        await Assert.That(X11EventBytes.TryReadDropMessage(raw, in Atoms, out _)).IsFalse();
    }

    /// <summary>Verifies a selection answer carries the request's fields, and a refused one names no property.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task WriteSelectionNotify_CarriesTheRequestAndTheOutcome()
    {
        var checkedCases = 0;
        Gen.Select(
            Gen.Long,
            Gen.Long,
            Gen.Long,
            Gen.Long,
            Gen.Long,
            Gen.Bool,
            static (requestor, selection, target, property, time, filled) => new Answered(new(requestor, selection, target, property, time), filled)).Sample(
            answered =>
            {
                checkedCases++;
                Span<byte> notify = stackalloc byte[XEventSize];
                X11EventBytes.WriteSelectionNotify(notify, answered.Request, answered.Filled);
                return MemoryMarshal.Read<int>(notify) == SelectionNotifyType
                    && MemoryMarshal.Read<long>(notify[NotifySelectionOffset..]) == answered.Request.Selection
                    && MemoryMarshal.Read<long>(notify[NotifyPropertyOffset..]) == (answered.Filled ? answered.Request.Property : 0);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies the position of a position step survives the way the protocol packs it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task TryReadDropMessage_Position_UnpacksThePointer()
    {
        var checkedCases = 0;
        Gen.Select(
            Gen.Int[0, HalfMax],
            Gen.Int[0, HalfMax],
            Gen.Long[0, long.MaxValue],
            static (x, y, time) => new X11DropMessage(X11DropMessageKind.Position, SourceWindow, 0, 0, 0, 0, x, y, time, 0, 0)).Sample(
            expected =>
            {
                checkedCases++;
                var raw = ClientMessage(Atoms.Position, SourceWindow, 0, ((long)expected.X << PackShift) | (long)expected.Y, expected.Time);
                return X11EventBytes.TryReadDropMessage(raw, in Atoms, out var message) && message == expected;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies each step of the protocol is told apart by its message type, and an unknown type is not a step.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryReadDropMessage_NamesEachStep()
    {
        const long flags = 1L << VersionShift;
        var enter = X11EventBytes.TryReadDropMessage(ClientMessage(Atoms.Enter, SourceWindow, flags, UriListAtom, 0), in Atoms, out var entered);
        var leave = X11EventBytes.TryReadDropMessage(ClientMessage(Atoms.Leave, SourceWindow, 0, 0, 0), in Atoms, out var left);
        var drop = X11EventBytes.TryReadDropMessage(ClientMessage(Atoms.Drop, SourceWindow, 0, DropTime, 0), in Atoms, out var dropped);
        var unknown = X11EventBytes.TryReadDropMessage(ClientMessage(UnknownAtom, SourceWindow, 0, 0, 0), in Atoms, out _);

        await Assert.That(enter).IsTrue();
        await Assert.That(entered).IsEqualTo(new(X11DropMessageKind.Enter, SourceWindow, flags, UriListAtom, 0, 0, 0, 0, 0, 0, 0));
        await Assert.That(leave).IsTrue();
        await Assert.That(left.Kind).IsEqualTo(X11DropMessageKind.Leave);
        await Assert.That(drop).IsTrue();
        await Assert.That(dropped.Time).IsEqualTo(DropTime);
        await Assert.That(unknown).IsFalse();
    }

    /// <summary>Verifies a selection answer is read as a converted step with its selection and property.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryReadDropMessage_SelectionNotify_IsConverted()
    {
        var raw = new byte[XEventSize];
        MemoryMarshal.Write(raw, SelectionNotifyType);
        MemoryMarshal.Write(raw.AsSpan(NotifySelectionOffset), DragSelectionAtom);
        MemoryMarshal.Write(raw.AsSpan(NotifyPropertyOffset), DataAtom);

        var read = X11EventBytes.TryReadDropMessage(raw, in Atoms, out var message);

        await Assert.That(read).IsTrue();
        await Assert.That(message).IsEqualTo(new(X11DropMessageKind.Converted, 0, 0, 0, 0, 0, 0, 0, 0, DragSelectionAtom, DataAtom));
    }

    /// <summary>Verifies whatever bytes arrive, the readers answer without throwing, and a refused event gives the default value.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task TryReadDropMessage_AnyBytes_NeverThrows()
    {
        var checkedCases = 0;
        Gen.Byte.Array[XEventSize].Sample(
            raw =>
            {
                checkedCases++;
                var read = X11EventBytes.TryReadDropMessage(raw, in Atoms, out var message);
                var requested = X11EventBytes.TryReadSelectionRequest(raw, out _);
                return requested && (read || message == default);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies a reply is written as a client message to the source with the sender, flags and action in their places.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WriteDropReply_PutsEachValueInItsPlace()
    {
        var message = new byte[XEventSize];

        X11EventBytes.WriteDropReply(message, ReplyTarget, new(StatusAtom, ReplyWindow, 1, ActionAtom));

        var type = MemoryMarshal.Read<long>(message.AsSpan(MessageTypeOffset));
        var window = MemoryMarshal.Read<long>(message.AsSpan(WindowOffset));
        var sender = MemoryMarshal.Cast<byte, long>(message.AsSpan(DataOffset))[0];
        var flags = MemoryMarshal.Cast<byte, long>(message.AsSpan(DataOffset))[1];
        var action = MemoryMarshal.Cast<byte, long>(message.AsSpan(DataOffset))[ActionValue];
        await Assert.That(MemoryMarshal.Read<int>(message)).IsEqualTo(ClientMessageType);
        await Assert.That(type).IsEqualTo(StatusAtom);
        await Assert.That(window).IsEqualTo(ReplyTarget);
        await Assert.That(sender).IsEqualTo(ReplyWindow);
        await Assert.That(flags).IsEqualTo(1L);
        await Assert.That(action).IsEqualTo(ActionAtom);
    }

    /// <summary>Verifies a leave step clears the drag that was over the window, and an enter step with no file type says the window does not take it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Handle_TypedSteps_UpdateTheOffer()
    {
        var offer = X11DropOffer.None;
        var entered = X11Drops.Handle(0, 0, in Atoms, ref offer, Step(X11DropMessageKind.Enter), out var none);
        var afterEnter = offer;
        var left = X11Drops.Handle(0, 0, in Atoms, ref offer, Step(X11DropMessageKind.Leave), out _);

        await Assert.That(entered).IsTrue();
        await Assert.That(afterEnter).IsEqualTo(new(SourceWindow, false));
        await Assert.That(none).IsEmpty();
        await Assert.That(left).IsTrue();
        await Assert.That(offer).IsEqualTo(X11DropOffer.None);
    }

    /// <summary>Verifies a converted step for a selection that is not the drag's is ignored.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Handle_ConvertedForAnotherSelection_IsIgnored()
    {
        var offer = new X11DropOffer(SourceWindow, true);

        var handled = X11Drops.Handle(0, 0, in Atoms, ref offer, Step(X11DropMessageKind.Converted) with { Selection = UnknownAtom }, out _);

        await Assert.That(handled).IsFalse();
        await Assert.That(offer).IsEqualTo(new(SourceWindow, true));
    }

    /// <summary>Makes a step from the source window with no other values.</summary>
    /// <param name="kind">Which step to make.</param>
    /// <returns>The step, from the source window, with every other value zero.</returns>
    private static X11DropMessage Step(X11DropMessageKind kind) => new(kind, SourceWindow, 0, 0, 0, 0, 0, 0, 0, 0, 0);

    /// <summary>Builds a client message.</summary>
    /// <param name="type">The message type atom.</param>
    /// <param name="source">The first value, the source window.</param>
    /// <param name="flags">The second value.</param>
    /// <param name="third">The third value.</param>
    /// <param name="fourth">The fourth value.</param>
    /// <returns>The XEvent bytes.</returns>
    private static byte[] ClientMessage(long type, long source, long flags, long third, long fourth)
    {
        var raw = new byte[XEventSize];
        MemoryMarshal.Write(raw, ClientMessageType);
        MemoryMarshal.Write(raw.AsSpan(MessageTypeOffset), type);
        var values = MemoryMarshal.Cast<byte, long>(raw.AsSpan(DataOffset));
        values[0] = source;
        values[1] = flags;
        values[ThirdValue] = third;
        values[FourthValue] = fourth;
        return raw;
    }

    /// <summary>A request and whether the answer fills its property.</summary>
    /// <param name="Request">The selection request that was answered.</param>
    /// <param name="Filled">Whether the answer filled the request's property.</param>
    private sealed record Answered(X11SelectionRequest Request, bool Filled);
}
