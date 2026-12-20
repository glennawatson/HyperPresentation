// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Net.Sockets;
using System.Text;
using CsCheck;
using HyperPresentation.Platform.Linux;
using HyperPresentation.Platform.Linux.Wayland;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using Microsoft.Win32.SafeHandles;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;
using WaylandNative = HyperPresentation.Platform.Linux.Wayland.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Drives the Wayland pieces one at a time with whatever a compositor, or another program behind it, could send: events in any order,
/// text of any kind, ids nothing made and numbers at their limits.
/// </summary>
public sealed class WaylandPiecesFuzzTests
{
    /// <summary>The most steps in one case.</summary>
    private const int MostSteps = 24;

    /// <summary>The largest side of a frame.</summary>
    private const int MostSide = 64;

    /// <summary>The range of numbers picks are made from.</summary>
    private const int Choices = 1_000;

    /// <summary>The longest a pump waits, in milliseconds.</summary>
    private const int WaitMilliseconds = 1_000;

    /// <summary>How far the object the window makes is from the last id taken before it: the manager and seat ids come first.</summary>
    private const int IdsBeforeTheObject = 3;

    /// <summary>Keeps a stranger's object clear of the window's own.</summary>
    private const uint Apart = 100;

    /// <summary>The event of a data source that says it is no longer wanted.</summary>
    private const int CancelledEvent = 2;

    /// <summary>The most arguments any event of the clipboard carries.</summary>
    private const int MostArguments = 5;

    /// <summary>What happens to a text input.</summary>
    private enum Typing
    {
        /// <summary>The keyboard focus arrives.</summary>
        Enter = 0,

        /// <summary>The focus leaves.</summary>
        Leave = 1,

        /// <summary>The input method describes what is being composed.</summary>
        Preedit = 2,

        /// <summary>The input method commits text.</summary>
        Commit = 3,

        /// <summary>The changes are applied.</summary>
        Done = 4,

        /// <summary>The window says where the text cursor is.</summary>
        Area = 5,

        /// <summary>An event the window does not act on.</summary>
        Other = 6,

        /// <summary>A control takes text.</summary>
        Start = 7,

        /// <summary>No control takes text.</summary>
        Stop = 8,
    }

    /// <summary>Gets text another program could send, with no null character, which ends a Wayland string early.</summary>
    private static Gen<string> Sent { get; } = FuzzValues.Text.Select(static text => (text ?? string.Empty).Replace('\0', ' '));

    /// <summary>Whatever numbers and text are written into messages are read back in order, one message after another.</summary>
    [Test]
    public void MessageWriter_AndReader_RoundTrip() =>
        Gen.Select(Gen.UInt, Gen.Int[0, ushort.MaxValue], Gen.UInt, Gen.Int, Sent, static (id, opcode, first, second, text) => new Message(id, opcode, first, second, text))
            .Array[0, MostSteps]
            .Sample(
                static messages =>
                {
                    var writer = new WaylandMessageWriter();
                    writer.WriteUInt(0);
                    writer.Clear();
                    foreach (var message in messages)
                    {
                        writer.Begin(message.Id, message.Opcode);
                        writer.WriteUInt(message.First);
                        writer.WriteInt(message.Second);
                        writer.WriteString(message.Text);
                        writer.End();
                    }

                    var stream = writer.Written;
                    foreach (var message in messages)
                    {
                        if (!WaylandMessageReader.TryReadHeader(stream, out var header) || header.ObjectId != message.Id || header.Opcode != message.Opcode)
                        {
                            return false;
                        }

                        var reader = new WaylandMessageReader(header, stream[WaylandHeader.Length..header.Size]);
                        if (reader.ReadUInt() != message.First || reader.ReadInt() != message.Second || reader.ReadString() != Encoding.UTF8.GetString(Encoding.UTF8.GetBytes(message.Text)))
                        {
                            return false;
                        }

                        stream = stream[header.Size..];
                    }

                    return stream.IsEmpty && writer.Length == writer.Written.Length;
                },
                iter: FuzzCounts.Iterations);

    /// <summary>Every whole event the compositor sends reaches the handler once, with its object and opcode.</summary>
    [Test]
    public void Connection_HandsEveryEventToTheHandler()
    {
        using var raw = new WaylandRawPeer();
        using var wake = new EventWake();
        Gen.Select(Gen.UInt, Gen.Int[0, ushort.MaxValue], static (id, opcode) => new Message(id, opcode, 0, 0, string.Empty))
            .Array[1, MostSteps]
            .Sample(
                messages =>
                {
                    var writer = new WaylandMessageWriter();
                    foreach (var message in messages)
                    {
                        writer.Begin(message.Id, message.Opcode);
                        writer.End();
                    }

                    raw.Peer.Send(writer.Written);
                    var seen = new List<Message>();
                    WaylandMessageHandler handler = (ref reader) => seen.Add(new(reader.Header.ObjectId, reader.Header.Opcode, 0, 0, string.Empty));
                    while (seen.Count < messages.Length && raw.Connection.Pump(WaitMilliseconds, wake, handler))
                    {
                        // The events may arrive in more than one read.
                    }

                    return seen.SequenceEqual(messages);
                },
                iter: FuzzCounts.CostlyIterations,
                threads: 1);
    }

    /// <summary>A drop position scales the pointer's place, and a place no screen has does not fail.</summary>
    [Test]
    public void DropPosition_IsThePlaceTimesTheScale() =>
        Gen.Select(FuzzValues.Double, FuzzValues.Double, FuzzValues.Double, static (x, y, scale) => new Place(x, y, scale)).Sample(
            static place =>
            {
                var found = WaylandDropPositions.Of(place.X, place.Y, place.Scale);
                return found == new DropPosition((int)Math.Round(place.X * place.Scale), (int)Math.Round(place.Y * place.Scale));
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Only the four states the window follows change the states, and each adds only itself, whatever else is listed.</summary>
    [Test]
    public void ToplevelStates_AddOnlyTheirOwnFlag() =>
        Gen.OneOf(Gen.UInt[0, 9], Gen.UInt).Array[0, MostSteps].Sample(
            static listed =>
            {
                var states = WindowStates.None;
                foreach (var state in listed)
                {
                    states = WaylandToplevelStates.Add(states, state);
                }

                return ((states & WindowStates.Maximized) != 0) == listed.Contains(WaylandToplevelStates.Maximized)
                    && ((states & WindowStates.FullScreen) != 0) == listed.Contains(WaylandToplevelStates.FullScreen)
                    && ((states & WindowStates.Active) != 0) == listed.Contains(WaylandToplevelStates.Activated)
                    && ((states & WindowStates.Hidden) != 0) == listed.Contains(WaylandToplevelStates.Suspended);
            },
            iter: FuzzCounts.Iterations);

    /// <summary>The window's object ids, globals, wheel steps and headers hold what they are given.</summary>
    [Test]
    public void Values_KeepWhatTheyAreGiven() =>
        Gen.UInt.Array[17].Sample(
            static v =>
            {
                var objects = new WaylandObjects
                {
                    Registry = v[0], Callback = v[1], Compositor = v[2], Shm = v[3], WmBase = v[4], Seat = v[5], Surface = v[6], XdgSurface = v[7],
                    Decoration = v[8], Toplevel = v[9], Pointer = v[10], CursorShapes = v[11], CursorDevice = v[12], Keyboard = v[13], Output = v[14],
                    FractionalScale = v[15], Viewport = v[16],
                };
                uint[] read =
                [
                    objects.Registry, objects.Callback, objects.Compositor, objects.Shm, objects.WmBase, objects.Seat, objects.Surface, objects.XdgSurface,
                    objects.Decoration, objects.Toplevel, objects.Pointer, objects.CursorShapes, objects.CursorDevice, objects.Keyboard, objects.Output,
                    objects.FractionalScale, objects.Viewport,
                ];
                var global = new WaylandGlobal(v[0], v[1]);
                var wheel = new WheelStep((int)v[2], (int)v[3]);
                return read.SequenceEqual(v) && global == global with { } && wheel.Upward == (int)v[3] && WaylandProtocol.FractionalScaleUnits > 0
                    && Enum.IsDefined(LinuxWindowSystem.Wayland) && Enum.IsDefined(DmabufEvent.BuffersReady);
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Any key or button code maps to a key, a button or nothing, a typed character is printable ASCII, and scrolling keeps its direction.</summary>
    [Test]
    public void EvdevInput_MapsAnyCode() =>
        Gen.Select(Gen.OneOf(Gen.UInt[0, 0x120], Gen.UInt), Gen.Bool, FuzzValues.Double, static (code, shift, amount) => new Code(code, shift, amount)).Sample(
            static input =>
            {
                var scalar = EvdevInput.ToScalar(input.Value, input.Shift);
                var scroll = EvdevInput.ToNotches(input.Amount);
                return Enum.IsDefined(EvdevInput.ToKey(input.Value)) && Enum.IsDefined(EvdevInput.ToButton(input.Value))
                    && (scalar == 0 || scalar is >= ' ' and < 0x7F) && (double.IsNaN(input.Amount) || scroll * input.Amount <= 0);
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Any keymap bytes are split into words that are in order, not empty and never start with a blank.</summary>
    [Test]
    public void XkbTokens_SplitAnyBytes() =>
        Gen.OneOf(Gen.Const((byte)' '), Gen.Const((byte)'<'), Gen.Const((byte)'>'), Gen.Const((byte)'"'), Gen.Const((byte)'/'), Gen.Const((byte)'#'), Gen.Const((byte)'\n'), Gen.Byte)
            .Array[0, MostSide]
            .Sample(
                static text =>
                {
                    var tokens = new XkbTokens(text);
                    var total = 0;
                    var words = 0;
                    while (tokens.Next(out var word))
                    {
                        total += word.Length;
                        if (word.IsEmpty || word[0] is (byte)' ' or (byte)'\n' or 0 || words > text.Length)
                        {
                            return false;
                        }

                        words++;
                    }

                    return total <= text.Length && !tokens.Next(out _);
                },
                iter: FuzzCounts.Iterations);

    /// <summary>What is sent over a socket with a descriptor arrives whole, with one descriptor.</summary>
    [Test]
    public void Transfers_CarryBytesAndOneDescriptor()
    {
        var folder = Directory.CreateTempSubdirectory("hp-transfer-").FullName;
        try
        {
            var path = Path.Combine(folder, "socket");
            using var listener = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
            listener.Bind(new UnixDomainSocketEndPoint(path));
            listener.Listen(1);
            using var sender = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
            sender.Connect(new UnixDomainSocketEndPoint(path));
            using var receiver = listener.Accept();
            receiver.Blocking = false;

            Gen.Byte.Array[1, MostSide * MostSide].Sample(
                bytes =>
                {
                    var descriptorSent = WaylandNative.MemfdCreate("hyperpresentation-fuzz", 0);
                    using var file = new SafeFileHandle(descriptorSent, true);
                    var queue = new Queue<int>();
                    Span<byte> got = new byte[bytes.Length];
                    var nothing = WaylandTransfers.Receive((int)receiver.Handle, got, queue) == WaylandTransfers.NothingYet;
                    WaylandTransfers.Send(sender, bytes, descriptorSent);
                    var count = 0;
                    while (count < bytes.Length)
                    {
                        count += WaylandTransfers.Receive((int)receiver.Handle, got[count..], queue);
                    }

                    var one = queue.Count == 1;
                    while (queue.TryDequeue(out var descriptor))
                    {
                        _ = WaylandNative.Close(descriptor);
                    }

                    return nothing && one && got.SequenceEqual(bytes);
                },
                iter: FuzzCounts.CostlyIterations,
                threads: 1);
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    /// <summary>A shared memory pool never hands out a buffer that is in use, and only takes back its own.</summary>
    [Test]
    public void ShmPool_HandsOutOnlyFreeBuffers() =>
        Gen.Select(Gen.Int[1, MostSide], Gen.Int[1, MostSide], Gen.Int[-1, 2].Array[0, MostSteps], static (width, height, picks) => new Frames(width, height, picks)).Sample(
            static frames =>
            {
                using var raw = new WaylandRawPeer();
                using var pool = new WaylandShmPool(raw.Connection, raw.Connection.NewId(), frames.Width, frames.Height);
                var busy = new bool[WaylandShmPool.BufferCount];
                foreach (var pick in frames.Picks)
                {
                    if (pick < 0 || pick >= busy.Length)
                    {
                        var free = Array.IndexOf(busy, false);
                        if (pool.TryAcquire(out var index) != (free >= 0) || index != free)
                        {
                            return false;
                        }

                        if (free >= 0)
                        {
                            busy[free] = true;
                            pool.Pixels(free).Fill(byte.MaxValue);
                        }

                        continue;
                    }

                    if (!pool.Release(pool.BufferId(pick)) || pool.Release(0))
                    {
                        return false;
                    }

                    busy[pick] = false;
                }

                return pool.Width == frames.Width && pool.Height == frames.Height && pool.Stride == frames.Width * sizeof(uint)
                    && pool.Pixels(0).Length == pool.Stride * frames.Height;
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

    /// <summary>A dmabuf pool is ready only when every buffer it asked for was made, and hands out only made buffers that are not in use.</summary>
    [Test]
    public void DmabufPool_HandsOutOnlyMadeBuffers() =>
        Gen.Select(Gen.Enum<PoolStep>(), Gen.Int[0, Choices], static (kind, pick) => new PoolAct(kind, pick)).Array[1, MostSteps].Sample(
            static run =>
            {
                using var raw = new WaylandRawPeer();
                var manager = raw.Connection.NewId();
                var pool = new WaylandDmabufPool(raw.Connection, manager);
                var model = new DmabufPoolModel();
                foreach (var act in run)
                {
                    if (!model.Apply(raw.Connection, pool, manager, act))
                    {
                        return false;
                    }
                }

                pool.Release();
                return pool.TakeFree() == -1 && pool.IsSettled;
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

    /// <summary>
    /// A text input follows the focus, and every composition it shows is ended before the next one, whatever order and text the input
    /// method sends.
    /// </summary>
    [Test]
    public void TextInput_EndsEveryCompositionItShows() =>
        Gen.Select(Gen.Enum<Typing>(), Sent, Sent, FuzzValues.Int, static (kind, text, more, number) => new Key(kind, text, more, number)).Array[1, MostSteps].Sample(
            static run =>
            {
                using var raw = new WaylandRawPeer();
                var deletions = 0;
                using var typed = new Signal<TypedCharacter>();
                using var deleted = new Signal<SurroundingDeletion>();
                using var recording = deleted.SubscribeSafe(_ => deletions++);
                using var input = new WaylandTextInput(raw.Connection, typed, deleted);
                var compositions = new List<string>();
                using var watching = input.Compositions.SubscribeSafe(composition => compositions.Add(composition.Text));
                var writer = new WaylandMessageWriter();
                var unattached = new WaylandMessageReader(default, default);
                if (input.TryHandle(0, 0, ref unattached))
                {
                    return false;
                }

                var before = raw.Connection.NewId();
                input.Attach(raw.Connection.NewId(), raw.Connection.NewId());
                var textInput = before + IdsBeforeTheObject;
                var entered = false;
                var wanted = false;
                foreach (var key in run)
                {
                    entered = key.Kind == Typing.Enter || (key.Kind != Typing.Leave && entered);
                    wanted = key.Kind == Typing.Start || (key.Kind != Typing.Stop && wanted);
                    if (!Use(input, textInput, writer, key) || input.IsEnabled != (entered && wanted))
                    {
                        return false;
                    }
                }

                var showing = false;
                foreach (var text in compositions)
                {
                    if (text.Length == 0 && !showing)
                    {
                        return false;
                    }

                    showing = text.Length != 0;
                }

                return deletions == 0 && input.CommitCount <= (uint)run.Length;
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

    /// <summary>
    /// The clipboard takes any event for its device, offers and sources. It keeps the text it was given until the compositor cancels
    /// it, and holds nothing before it is attached.
    /// </summary>
    [Test]
    public void Clipboard_KeepsItsOwnTextUntilCancelled() =>
        Gen.Select(Gen.Int[0, 7].Array[0, MostSteps], Sent, Gen.Int[1, Choices], static (opcodes, text, id) => new Offered(opcodes, text, (uint)id)).Sample(
            static offered =>
            {
                using var raw = new WaylandRawPeer();
                using var clipboard = new WaylandClipboard(raw.Connection);
                var payload = SelectionPayload.Text(offered.Text);
                if (clipboard.SetSelection(payload, 1) || clipboard.StartDrag(payload, 1, 1) || clipboard.Read("x") is not null || clipboard.GetFiles() is not null)
                {
                    return false;
                }

                var next = raw.Connection.NewId();
                clipboard.Attach(raw.Connection.NewId(), raw.Connection.NewId());
                var device = next + IdsBeforeTheObject;
                if (!clipboard.SetSelection(payload, 1) || clipboard.StartDrag(payload, 1, 0) || !clipboard.StartDrag(payload, 1, 1))
                {
                    return false;
                }

                var source = device + 1;
                var expected = Encoding.UTF8.GetString(Encoding.UTF8.GetBytes(offered.Text));
                var owned = clipboard.GetText() == expected;

                clipboard.Scale = offered.Id;
                foreach (var opcode in offered.Opcodes)
                {
                    Hear(clipboard, device, opcode, offered.Id + Apart);
                    Name(clipboard, offered.Id + Apart, 0, "text/uri-list");
                }

                // A request to send, with no descriptor waiting, is let be, and a cancel ends the clipboard's ownership.
                Name(clipboard, source, 1, "text/plain");
                Hear(clipboard, source, CancelledEvent, offered.Id);
                return owned && clipboard.DragX >= 0 && clipboard.DragY >= 0 && clipboard.Drops is not null && clipboard.Dropped is not null;
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

    /// <summary>Gives the clipboard an event whose arguments are all one number.</summary>
    /// <param name="clipboard">The clipboard.</param>
    /// <param name="objectId">The object the event is for.</param>
    /// <param name="opcode">The event.</param>
    /// <param name="value">The number every argument has.</param>
    private static void Hear(WaylandClipboard clipboard, uint objectId, int opcode, uint value)
    {
        var writer = new WaylandMessageWriter();
        writer.Begin(objectId, opcode);
        for (var i = 0; i < MostArguments; i++)
        {
            writer.WriteUInt(value);
        }

        writer.End();
        Give(clipboard, writer);
    }

    /// <summary>Gives the clipboard an event that names a kind of data.</summary>
    /// <param name="clipboard">The clipboard.</param>
    /// <param name="objectId">The object the event is for.</param>
    /// <param name="opcode">The event.</param>
    /// <param name="type">The kind.</param>
    private static void Name(WaylandClipboard clipboard, uint objectId, int opcode, string type)
    {
        var writer = new WaylandMessageWriter();
        writer.Begin(objectId, opcode);
        writer.WriteString(type);
        writer.End();
        Give(clipboard, writer);
    }

    /// <summary>Gives the clipboard the message a writer holds.</summary>
    /// <param name="clipboard">The clipboard.</param>
    /// <param name="writer">The message.</param>
    private static void Give(WaylandClipboard clipboard, WaylandMessageWriter writer)
    {
        _ = WaylandMessageReader.TryReadHeader(writer.Written, out var header);
        var reader = new WaylandMessageReader(header, writer.Written[WaylandHeader.Length..]);
        _ = clipboard.TryHandle(header.ObjectId, header.Opcode, ref reader);
    }

    /// <summary>Does one thing to a text input: a call from the window, or an event from the compositor.</summary>
    /// <param name="input">The text input.</param>
    /// <param name="textInput">Its object.</param>
    /// <param name="writer">Builds an event's arguments.</param>
    /// <param name="key">The call or event.</param>
    /// <returns><see langword="false"/> when the text input did not take an event of its own.</returns>
    private static bool Use(WaylandTextInput input, uint textInput, WaylandMessageWriter writer, Key key)
    {
        switch (key.Kind)
        {
            case Typing.Area:
            {
                input.SetArea(key.Number, key.Number, key.Number, key.Number);
                return true;
            }

            case Typing.Start:
            {
                input.Start(new(new(key.Number, key.Number, key.Number, key.Number), (TextContentPurpose)key.Number, (TextContentHints)key.Number));
                return true;
            }

            case Typing.Stop:
            {
                input.Stop();
                return true;
            }

            default:
            {
                return Tell(input, textInput, writer, key);
            }
        }
    }

    /// <summary>Gives a text input one event.</summary>
    /// <param name="input">The text input.</param>
    /// <param name="textInput">Its object.</param>
    /// <param name="writer">Builds the event's arguments.</param>
    /// <param name="key">The event.</param>
    /// <returns>Whether the text input took it as its own.</returns>
    private static bool Tell(WaylandTextInput input, uint textInput, WaylandMessageWriter writer, Key key)
    {
        var opcode = key.Kind switch
        {
            Typing.Enter => WaylandTextInput.EnterEvent,
            Typing.Leave => WaylandTextInput.LeaveEvent,
            Typing.Preedit => WaylandTextInput.PreeditStringEvent,
            Typing.Commit => WaylandTextInput.CommitStringEvent,
            Typing.Done => WaylandTextInput.DoneEvent,
            _ => WaylandTextInput.DeleteSurroundingTextEvent,
        };
        writer.Clear();
        writer.Begin(textInput, opcode);
        if (key.Text.Length == 0)
        {
            writer.WriteUInt(0);
        }
        else
        {
            writer.WriteString(key.Text);
        }

        writer.WriteInt(key.Number);
        writer.WriteInt(key.More.Length - 1);
        writer.End();
        _ = WaylandMessageReader.TryReadHeader(writer.Written, out var header);
        var reader = new WaylandMessageReader(header, writer.Written[WaylandHeader.Length..]);
        return input.TryHandle(textInput, opcode, ref reader);
    }

    /// <summary>A message.</summary>
    /// <param name="Id">The object.</param>
    /// <param name="Opcode">The opcode.</param>
    /// <param name="First">A number.</param>
    /// <param name="Second">Another number.</param>
    /// <param name="Text">A string.</param>
    private sealed record Message(uint Id, int Opcode, uint First, int Second, string Text);

    /// <summary>A pointer's place.</summary>
    /// <param name="X">From the left.</param>
    /// <param name="Y">From the top.</param>
    /// <param name="Scale">The scale.</param>
    private sealed record Place(double X, double Y, double Scale);

    /// <summary>A key code.</summary>
    /// <param name="Value">The code.</param>
    /// <param name="Shift">Whether Shift is held.</param>
    /// <param name="Amount">A scroll amount.</param>
    private sealed record Code(uint Value, bool Shift, double Amount);

    /// <summary>A pool's size and what is asked of it.</summary>
    /// <param name="Width">The width.</param>
    /// <param name="Height">The height.</param>
    /// <param name="Picks">The buffer to release, or another number to acquire one.</param>
    private sealed record Frames(int Width, int Height, int[] Picks);

    /// <summary>One thing that happens to a text input.</summary>
    /// <param name="Kind">What happens.</param>
    /// <param name="Text">The text sent.</param>
    /// <param name="More">Gives the end of the selection.</param>
    /// <param name="Number">A number.</param>
    private sealed record Key(Typing Kind, string Text, string More, int Number);

    /// <summary>What happens to a clipboard.</summary>
    /// <param name="Opcodes">The events of its device.</param>
    /// <param name="Text">The text copied.</param>
    /// <param name="Id">A number the compositor sends.</param>
    private sealed record Offered(int[] Opcodes, string Text, uint Id);
}
