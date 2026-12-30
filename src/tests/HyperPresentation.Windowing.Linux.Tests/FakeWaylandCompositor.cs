// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using HyperPresentation.Platform.Linux.Wayland;
using WaylandNative = HyperPresentation.Platform.Linux.Wayland.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// A Wayland compositor that runs inside the test process on its own socket, so a window can be opened and driven without a display.
/// It answers the setup requests the window makes, records every request, and sends the events a test asks for.
/// </summary>
[DebuggerDisplay("FakeWaylandCompositor: {SocketPath}")]
internal sealed class FakeWaylandCompositor : IDisposable
{
    /// <summary>The token the compositor grants a window that asks for one.</summary>
    internal const string GrantedToken = "granted-token";

    /// <summary>The first id the compositor gives to objects it makes itself.</summary>
    private const uint FirstServerObject = 0xFF000000;

    /// <summary>The size of the buffer requests are read into.</summary>
    private const int ReceiveCapacity = 64 * 1024;

    /// <summary>The wl_display object id.</summary>
    private const uint DisplayId = 1;

    /// <summary>The wl_display.error event.</summary>
    private const int DisplayError = 0;

    /// <summary>The wl_registry.global event.</summary>
    private const int RegistryGlobal = 0;

    /// <summary>The wl_callback.done event.</summary>
    private const int CallbackDone = 0;

    /// <summary>The xdg_surface.configure event.</summary>
    private const int XdgSurfaceConfigure = 0;

    /// <summary>The xdg_toplevel.configure event.</summary>
    private const int ToplevelConfigure = 0;

    /// <summary>The xdg_toplevel.close event.</summary>
    private const int ToplevelClose = 1;

    /// <summary>The xdg_wm_base.ping event.</summary>
    private const int WmBasePing = 0;

    /// <summary>The wl_buffer.release event.</summary>
    private const int BufferRelease = 0;

    /// <summary>The wl_seat.capabilities event.</summary>
    private const int SeatCapabilities = 0;

    /// <summary>The wl_output.scale event.</summary>
    private const int OutputScale = 3;

    /// <summary>The zxdg_exported_v2.handle event.</summary>
    private const int ExportedHandle = 0;

    /// <summary>The zxdg_toplevel_decoration_v1.configure event.</summary>
    private const int DecorationConfigure = 0;

    /// <summary>The zwp_linux_dmabuf_v1.modifier event.</summary>
    private const int DmabufModifier = 1;

    /// <summary>The zwp_linux_buffer_params_v1.created event.</summary>
    private const int ParamsCreated = 0;

    /// <summary>The zwp_linux_buffer_params_v1.failed event.</summary>
    private const int ParamsFailed = 1;

    /// <summary>The DRM format the window asks for.</summary>
    private const uint Xrgb8888 = 0x34325258;

    /// <summary>The decoration mode in which the compositor draws the title bar and frame.</summary>
    private const uint ServerSide = 2;

    /// <summary>The capability bits of a seat with a pointer and a keyboard.</summary>
    private const uint PointerAndKeyboard = 3;

    /// <summary>The number of fraction bits of a Wayland fixed point number.</summary>
    private const double FixedScale = 256.0;

    /// <summary>The zwp_text_input_v3.leave event.</summary>
    private const int TextInputLeave = 1;

    /// <summary>The zwp_text_input_v3.preedit_string event.</summary>
    private const int TextInputPreedit = 2;

    /// <summary>The zwp_text_input_v3.commit_string event.</summary>
    private const int TextInputCommit = 3;

    /// <summary>The zwp_text_input_v3.delete_surrounding_text event.</summary>
    private const int TextInputDelete = 4;

    /// <summary>The zwp_text_input_v3.done event.</summary>
    private const int TextInputDone = 5;

    /// <summary>The bytes of a state in a toplevel configure event.</summary>
    private const int StateBytes = 4;

    /// <summary>The wl_keyboard format for XKB text.</summary>
    private const uint XkbTextFormat = 1;

    /// <summary>The interface name of the toplevel.</summary>
    private const string ToplevelInterface = "xdg_toplevel";

    /// <summary>The interface name of a data offer.</summary>
    private const string DataOfferInterface = "wl_data_offer";

    /// <summary>The interface name of the data source.</summary>
    private const string DataSourceInterface = "wl_data_source";

    /// <summary>The interface name of the data device.</summary>
    private const string DataDeviceInterface = "wl_data_device";

    /// <summary>The wl_data_device.data_offer event.</summary>
    private const int DataDeviceDataOffer = 0;

    /// <summary>The wl_data_device.enter event.</summary>
    private const int DataDeviceEnter = 1;

    /// <summary>The wl_data_device.leave event.</summary>
    private const int DataDeviceLeave = 2;

    /// <summary>The wl_data_device.drop event.</summary>
    private const int DataDeviceDrop = 4;

    /// <summary>The wl_data_device.selection event.</summary>
    private const int DataDeviceSelection = 5;

    /// <summary>The wl_data_offer.offer event.</summary>
    private const int DataOfferOffer = 0;

    /// <summary>The wl_data_offer.source_actions event.</summary>
    private const int DataOfferSourceActions = 1;

    /// <summary>The wl_data_source.dnd_finished event.</summary>
    private const int DataSourceDndFinished = 4;

    /// <summary>The wl_data_source.send event.</summary>
    private const int DataSourceSend = 1;

    /// <summary>The wl_data_source.cancelled event.</summary>
    private const int DataSourceCancelled = 2;

    /// <summary>The number of ends of a pipe.</summary>
    private const int PipeEnds = 2;

    /// <summary>The bytes read from a pipe at a time.</summary>
    private const int ChunkSize = 4096;

    /// <summary>The size of a pollfd.</summary>
    private const int PollSize = 8;

    /// <summary>The longest the fake waits for a request or for the window to read a pipe, in milliseconds.</summary>
    private const int PipeWaitMilliseconds = 5000;

    /// <summary>The globals the compositor offers: the interface, its version, and whether the options turn it on.</summary>
    private static readonly string[] GlobalNames =
    [
        "wl_compositor",
        "wl_shm",
        "xdg_wm_base",
        "wl_seat",
        "wl_output",
        "wl_data_device_manager",
        "zxdg_exporter_v2",
        "wp_fractional_scale_manager_v1",
        "wp_viewporter",
        "zxdg_decoration_manager_v1",
        "wp_cursor_shape_manager_v1",
        "zwp_linux_dmabuf_v1",
        "zwp_text_input_manager_v3",
        "xdg_activation_v1",
        "xdg_toplevel_icon_manager_v1",
    ];

    /// <summary>The versions of the globals, in the order of <see cref="GlobalNames"/>.</summary>
    private static readonly uint[] GlobalVersions = [4, 1, 1, 5, 2, 3, 1, 1, 1, 1, 1, 3, 1, 1, 1];

    /// <summary>What the compositor offers.</summary>
    private readonly FakeWaylandOptions _options;

    /// <summary>The folder that holds the socket.</summary>
    private readonly DirectoryInfo _directory;

    /// <summary>The socket that waits for the window.</summary>
    private readonly Socket _listener;

    /// <summary>The thread that reads the window's requests.</summary>
    private readonly Thread _thread;

    /// <summary>Guards everything the thread and the test both touch.</summary>
    private readonly Lock _gate = new();

    /// <summary>The interface of each object the window made.</summary>
    private readonly Dictionary<uint, string> _objects = new() { [DisplayId] = "wl_display" };

    /// <summary>The newest object of each interface.</summary>
    private readonly Dictionary<string, uint> _latest = [with(StringComparer.Ordinal)];

    /// <summary>Every request taken, oldest first.</summary>
    private readonly List<WaylandRequest> _requests = [];

    /// <summary>Builds the events that are sent.</summary>
    private readonly WaylandMessageWriter _writer = new();

    /// <summary>The window's end of the connection once it has connected.</summary>
    private WaylandTestSocket? _client;

    /// <summary>The next serial.</summary>
    private uint _serial;

    /// <summary>The next id for an object the compositor makes.</summary>
    private uint _nextServerObject = FirstServerObject;

    /// <summary>Whether the first configure was sent.</summary>
    private bool _configured;

    /// <summary>The buffer the window last attached, or 0.</summary>
    private uint _attached;

    /// <summary>The text of the clipboard offer the compositor made.</summary>
    private byte[] _selectionData = [];

    /// <summary>The text of the drag the compositor made.</summary>
    private string _dragText = string.Empty;

    /// <summary>The offer of the drag over the window, or 0.</summary>
    private uint _dragOffer;

    /// <summary>Initializes a new instance of the <see cref="FakeWaylandCompositor"/> class and starts listening.</summary>
    /// <param name="options">What the compositor offers.</param>
    internal FakeWaylandCompositor(FakeWaylandOptions options)
    {
        _options = options;
        _directory = Directory.CreateTempSubdirectory("hyperpresentation-wayland");
        SocketPath = Path.Combine(_directory.FullName, "wayland-test");
        _listener = new(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        _listener.Bind(new UnixDomainSocketEndPoint(SocketPath));
        _listener.Listen(1);
        _thread = new(Serve) { IsBackground = true, Name = "FakeWaylandCompositor" };
        _thread.Start();
    }

    /// <summary>Gets the path of the socket, which is what the window's environment names.</summary>
    internal string SocketPath { get; }

    /// <summary>Gets the id of the data offer the compositor made last, or 0.</summary>
    internal uint LastOffer { get; private set; }

    /// <summary>Gets the requests taken so far, oldest first.</summary>
    internal IReadOnlyList<WaylandRequest> Requests
    {
        get
        {
            lock (_gate)
            {
                return [.. _requests];
            }
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _client?.Dispose();
        _listener.Dispose();
        _thread.Join();
        _directory.Delete(recursive: true);
    }

    /// <summary>Counts the requests of one kind.</summary>
    /// <param name="name">The request name.</param>
    /// <returns>The count.</returns>
    internal int Count(string name) => Requests.Count(found => found.Name == name);

    /// <summary>Finds the newest request of one kind.</summary>
    /// <param name="name">The request name.</param>
    /// <returns>The request, or <see langword="null"/> when none was taken.</returns>
    internal WaylandRequest? Last(string name) => Requests.LastOrDefault(found => found.Name == name);

    /// <summary>Gives the window its toplevel size and state, as a compositor does when the user resizes or maximizes it.</summary>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="states">The states, such as maximized.</param>
    internal void SendConfigure(int width, int height, uint[] states)
    {
        lock (_gate)
        {
            Configure(width, height, states);
        }
    }

    /// <summary>Sends an event the window has no use for, as a newer compositor does.</summary>
    /// <param name="interfaceName">The interface of the object the event is for.</param>
    /// <param name="opcode">The event number.</param>
    /// <param name="values">The numbers of the event.</param>
    internal void SendEvent(string interfaceName, int opcode, params uint[] values) => Send(IdOf(interfaceName), opcode, writer => WriteUInts(writer, values));

    /// <summary>Sends an event to a particular object, which may be one the window never made.</summary>
    /// <param name="objectId">The object.</param>
    /// <param name="opcode">The event number.</param>
    /// <param name="values">The numbers of the event.</param>
    internal void SendTo(uint objectId, int opcode, params uint[] values) => Send(objectId, opcode, writer => WriteUInts(writer, values));

    /// <summary>Asks the window's data source for its text, then closes the pipe it would write to before the window can.</summary>
    /// <param name="mimeType">The kind of data asked for.</param>
    internal void HangUpOnSource(string mimeType)
    {
        Span<int> ends = stackalloc int[PipeEnds];
        if (WaylandNative.Pipe(ends, 0) != 0)
        {
            return;
        }

        _ = WaylandNative.Close(ends[0]);
        lock (_gate)
        {
            _writer.Begin(IdOf(DataSourceInterface), DataSourceSend);
            _writer.WriteString(mimeType);
            _writer.End();
            _client!.SendWithDescriptor(_writer.Written, ends[1]);
            _writer.Clear();
        }

        _ = WaylandNative.Close(ends[1]);
    }

    /// <summary>Tells the window a global went away. The window keeps the globals it already bound.</summary>
    /// <param name="name">The numeric name of the global.</param>
    internal void SendGlobalRemoved(uint name) => Send(_latest.GetValueOrDefault("wl_registry"), 1, writer => writer.WriteUInt(name));

    /// <summary>Offers a global after the window has opened.</summary>
    /// <param name="name">The global's name.</param>
    /// <param name="interfaceName">The interface.</param>
    /// <param name="version">The version.</param>
    internal void SendGlobal(uint name, string interfaceName, uint version) => Send(_latest.GetValueOrDefault("wl_registry"), RegistryGlobal, writer =>
    {
        writer.WriteUInt(name);
        writer.WriteString(interfaceName);
        writer.WriteUInt(version);
    });

    /// <summary>Reports a protocol error, which ends the connection.</summary>
    /// <param name="objectId">The object the error is about.</param>
    /// <param name="code">The error code.</param>
    /// <param name="message">The message.</param>
    internal void SendError(uint objectId, uint code, string message) => Send(
        DisplayId,
        DisplayError,
        writer =>
        {
            writer.WriteUInt(objectId);
            writer.WriteUInt(code);
            writer.WriteString(message);
        });

    /// <summary>Gives the text input the keyboard focus of the window's surface, as the compositor does when the window is focused.</summary>
    internal void SendTextInputEnter() => SendToTextInput(0, writer => writer.WriteUInt(IdOf("wl_surface")));

    /// <summary>Takes the keyboard focus from the text input.</summary>
    internal void SendTextInputLeave() => SendToTextInput(TextInputLeave, writer => writer.WriteUInt(IdOf("wl_surface")));

    /// <summary>Sends the text the input method is building.</summary>
    /// <param name="text">The preedit text, or <see langword="null"/> for none.</param>
    /// <param name="begin">The cursor start in UTF-8 bytes.</param>
    /// <param name="end">The cursor end in UTF-8 bytes.</param>
    internal void SendPreedit(string? text, int begin, int end) => SendToTextInput(
        TextInputPreedit,
        writer =>
        {
            writer.WriteString(text ?? string.Empty);
            writer.WriteInt(begin);
            writer.WriteInt(end);
        });

    /// <summary>Sends the text the user committed in the input method.</summary>
    /// <param name="text">The text.</param>
    internal void SendCommitString(string text) => SendToTextInput(TextInputCommit, writer => writer.WriteString(text));

    /// <summary>Sends the delete_surrounding_text event.</summary>
    /// <param name="before">The bytes before the cursor.</param>
    /// <param name="after">The bytes after the cursor.</param>
    internal void SendDeleteSurrounding(uint before, uint after) => SendToTextInput(TextInputDelete, writer => WriteUInts(writer, [before, after]));

    /// <summary>Sends the done event that applies the changes sent before it.</summary>
    /// <param name="serial">The number of commits the compositor has seen.</param>
    internal void SendTextInputDone(uint serial) => SendToTextInput(TextInputDone, writer => writer.WriteUInt(serial));

    /// <summary>Signals an orderly end even if the compositor is still reading the window's opening requests.</summary>
    internal void EndEvents()
    {
        lock (_gate)
        {
            _client!.EndEvents();
        }
    }

    /// <summary>Closes both sides of the connection, including any unread requests.</summary>
    internal void Disconnect() => _client?.Dispose();

    /// <summary>Sends bytes as they are, such as an event cut short.</summary>
    /// <param name="bytes">The bytes.</param>
    internal void SendRaw(byte[] bytes)
    {
        lock (_gate)
        {
            _client?.Send(bytes);
        }
    }

    /// <summary>Asks the window to close.</summary>
    internal void SendClose() => Send(IdOf(ToplevelInterface), ToplevelClose, static _ => { });

    /// <summary>Pings the window, which must answer with a pong.</summary>
    /// <param name="serial">The serial to answer with.</param>
    internal void SendPing(uint serial) => Send(IdOf("xdg_wm_base"), WmBasePing, writer => writer.WriteUInt(serial));

    /// <summary>Tells the window which scale the display has.</summary>
    /// <param name="factor">The scale.</param>
    internal void SendOutputScale(int factor) => Send(IdOf("wl_output"), OutputScale, writer => writer.WriteInt(factor));

    /// <summary>Tells the window who draws its title bar and frame.</summary>
    /// <param name="mode">The decoration mode.</param>
    internal void SendDecorationMode(uint mode) => Send(IdOf("zxdg_toplevel_decoration_v1"), DecorationConfigure, writer => writer.WriteUInt(mode));

    /// <summary>Tells the window the scale of its surface in 120ths.</summary>
    /// <param name="units">The scale in 120ths.</param>
    internal void SendPreferredScale(uint units) => Send(IdOf("wp_fractional_scale_v1"), 0, writer => writer.WriteUInt(units));

    /// <summary>Tells the window what its seat can do.</summary>
    /// <param name="capabilities">The capability bits.</param>
    internal void SendCapabilities(uint capabilities) => Send(IdOf("wl_seat"), SeatCapabilities, writer => writer.WriteUInt(capabilities));

    /// <summary>Sends a pointer event.</summary>
    /// <param name="opcode">The wl_pointer event.</param>
    /// <param name="values">The numbers of the event; fractions are given as already fixed point.</param>
    internal void SendPointer(int opcode, params int[] values) => Send(IdOf("wl_pointer"), opcode, writer => WriteInts(writer, values));

    /// <summary>Sends a keyboard event.</summary>
    /// <param name="opcode">The wl_keyboard event.</param>
    /// <param name="values">The numbers of the event.</param>
    internal void SendKeyboard(int opcode, params uint[] values) => Send(IdOf("wl_keyboard"), opcode, writer => WriteUInts(writer, values));

    /// <summary>Sends the keyboard layout as a file, as a compositor does when the keyboard is made.</summary>
    /// <param name="text">The layout text.</param>
    internal void SendKeymap(string text) => SendKeymap(text, XkbTextFormat);

    /// <summary>Sends the keyboard layout as a file in a given format.</summary>
    /// <param name="text">The layout text.</param>
    /// <param name="format">The wl_keyboard format.</param>
    internal void SendKeymap(string text, uint format)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        var descriptor = WaylandNative.MemfdCreate("hyperpresentation-keymap", 0);
        File.WriteAllBytes($"/proc/self/fd/{descriptor}", bytes);
        lock (_gate)
        {
            _writer.Begin(IdOf("wl_keyboard"), 0);
            _writer.WriteUInt(format);
            _writer.WriteUInt((uint)bytes.Length);
            _writer.End();
            _client!.SendWithDescriptor(_writer.Written, descriptor);
            _writer.Clear();
        }

        _ = WaylandNative.Close(descriptor);
    }

    /// <summary>Makes text the clipboard, as another program copying does.</summary>
    /// <param name="text">The text.</param>
    internal void OfferClipboard(string text)
    {
        lock (_gate)
        {
            _selectionData = Encoding.UTF8.GetBytes(text);
            var offer = _nextServerObject++;
            LastOffer = offer;
            _objects[offer] = DataOfferInterface;
            SendLocked(IdOf(DataDeviceInterface), DataDeviceDataOffer, writer => writer.WriteUInt(offer));
            SendLocked(offer, DataOfferOffer, static writer => writer.WriteString("text/plain;charset=utf-8"));
            SendLocked(offer, DataOfferSourceActions, static writer => writer.WriteUInt(0));
            SendLocked(IdOf(DataDeviceInterface), DataDeviceSelection, writer => writer.WriteUInt(offer));
        }
    }

    /// <summary>Empties the clipboard.</summary>
    internal void ClearClipboard() => Send(IdOf(DataDeviceInterface), DataDeviceSelection, static writer => writer.WriteUInt(0));

    /// <summary>Starts a drag over the window, offering one kind of data.</summary>
    /// <param name="mimeType">The kind of data.</param>
    /// <param name="text">What the offer gives when it is received.</param>
    internal void StartDrag(string mimeType, string text)
    {
        lock (_gate)
        {
            _dragText = text;
            _dragOffer = _nextServerObject++;
            LastOffer = _dragOffer;
            _objects[_dragOffer] = DataOfferInterface;
            var offer = _dragOffer;
            SendLocked(IdOf(DataDeviceInterface), DataDeviceDataOffer, writer => writer.WriteUInt(offer));
            SendLocked(offer, DataOfferOffer, writer => writer.WriteString(mimeType));
            SendLocked(IdOf(DataDeviceInterface), DataDeviceEnter, writer => WriteEnter(writer, offer));
        }
    }

    /// <summary>Lets the drag go over the window.</summary>
    internal void DropDrag() => Send(IdOf(DataDeviceInterface), DataDeviceDrop, static _ => { });

    /// <summary>Takes the drag away from the window without a drop.</summary>
    internal void LeaveDrag() => Send(IdOf(DataDeviceInterface), DataDeviceLeave, static _ => { });

    /// <summary>Asks the window's data source for its text, as another program pasting does.</summary>
    /// <param name="mimeType">The kind of data asked for.</param>
    /// <returns>The text the window wrote, or <see langword="null"/> when it wrote none in time.</returns>
    internal string? ReadSource(string mimeType) => ReadSourceBytes(mimeType) is { } bytes ? Encoding.UTF8.GetString(bytes) : null;

    /// <summary>Asks the window's newest data source for one kind of data.</summary>
    /// <param name="mimeType">The kind of data asked for.</param>
    /// <returns>The bytes the window wrote, or <see langword="null"/> when it wrote none in time.</returns>
    internal byte[]? ReadSourceBytes(string mimeType)
    {
        Span<int> ends = stackalloc int[PipeEnds];
        if (WaylandNative.Pipe(ends, 0) != 0)
        {
            return null;
        }

        lock (_gate)
        {
            _writer.Begin(IdOf(DataSourceInterface), DataSourceSend);
            _writer.WriteString(mimeType);
            _writer.End();
            _client!.SendWithDescriptor(_writer.Written, ends[1]);
            _writer.Clear();
        }

        _ = WaylandNative.Close(ends[1]);
        var data = ReadAll(ends[0]);
        _ = WaylandNative.Close(ends[0]);
        return data;
    }

    /// <summary>Makes a clipboard of one kind of data, as another program copying files or a picture does.</summary>
    /// <param name="mimeType">The kind.</param>
    /// <param name="data">The bytes it gives when asked.</param>
    internal void OfferClipboardData(string mimeType, byte[] data)
    {
        lock (_gate)
        {
            _selectionData = data;
            var offer = _nextServerObject++;
            LastOffer = offer;
            _objects[offer] = DataOfferInterface;
            SendLocked(IdOf(DataDeviceInterface), DataDeviceDataOffer, writer => writer.WriteUInt(offer));
            SendLocked(offer, DataOfferOffer, writer => writer.WriteString(mimeType));
            SendLocked(IdOf(DataDeviceInterface), DataDeviceSelection, writer => writer.WriteUInt(offer));
        }
    }

    /// <summary>Tells the window the drag target finished with the data.</summary>
    internal void FinishDrag() => Send(IdOf(DataSourceInterface), DataSourceDndFinished, static _ => { });

    /// <summary>Tells the window another program took the clipboard.</summary>
    internal void CancelSource() => Send(IdOf(DataSourceInterface), DataSourceCancelled, static _ => { });

    /// <summary>Gets the id of the newest object of an interface.</summary>
    /// <param name="interfaceName">The interface.</param>
    /// <returns>The id, or 0 when there is none.</returns>
    internal uint IdOf(string interfaceName)
    {
        lock (_gate)
        {
            return _latest.GetValueOrDefault(interfaceName);
        }
    }

    /// <summary>Writes numbers as the words of an event.</summary>
    /// <param name="writer">The event being built.</param>
    /// <param name="values">The numbers.</param>
    private static void WriteInts(WaylandMessageWriter writer, int[] values)
    {
        foreach (var value in values)
        {
            writer.WriteInt(value);
        }
    }

    /// <summary>Writes unsigned numbers as the words of an event.</summary>
    /// <param name="writer">The event being built.</param>
    /// <param name="values">The numbers.</param>
    private static void WriteUInts(WaylandMessageWriter writer, uint[] values)
    {
        foreach (var value in values)
        {
            writer.WriteUInt(value);
        }
    }

    /// <summary>Writes the arguments of a drag entering the window.</summary>
    /// <param name="writer">The event being built.</param>
    /// <param name="offer">The offer that describes the drag.</param>
    private static void WriteEnter(WaylandMessageWriter writer, uint offer)
    {
        writer.WriteUInt(1);
        writer.WriteUInt(0);
        writer.WriteInt(0);
        writer.WriteInt(0);
        writer.WriteUInt(offer);
    }

    /// <summary>Reads a pipe until it ends or nothing comes for a while.</summary>
    /// <param name="descriptor">The read end.</param>
    /// <returns>The text, or <see langword="null"/> when none came.</returns>
    private static byte[]? ReadAll(int descriptor)
    {
        Span<byte> wait = stackalloc byte[PollSize];
        wait.Clear();
        MemoryMarshal.Write(wait, descriptor);
        MemoryMarshal.Write(wait[sizeof(int)..], (short)1);
        Span<byte> chunk = stackalloc byte[ChunkSize];
        using var all = new MemoryStream();
        while (WaylandNative.Poll(wait, 1, PipeWaitMilliseconds) > 0)
        {
            var count = WaylandNative.Read(descriptor, chunk, ChunkSize);
            if (count <= 0)
            {
                break;
            }

            all.Write(chunk[..(int)count]);
        }

        return all.Length == 0 ? null : all.ToArray();
    }

    /// <summary>Writes bytes into a descriptor and closes it, as the owner of a selection does.</summary>
    /// <param name="descriptor">The write end of a pipe.</param>
    /// <param name="bytes">The bytes.</param>
    private static void WriteAndClose(int descriptor, byte[] bytes)
    {
        _ = WaylandNative.Write(descriptor, bytes, (nuint)bytes.Length);
        _ = WaylandNative.Close(descriptor);
    }

    /// <summary>Sends an event of the text input.</summary>
    /// <param name="opcode">The event.</param>
    /// <param name="arguments">Writes the arguments.</param>
    private void SendToTextInput(int opcode, Action<WaylandMessageWriter> arguments) => Send(IdOf("zwp_text_input_v3"), opcode, arguments);

    /// <summary>Sends an event of an object.</summary>
    /// <param name="objectId">The object.</param>
    /// <param name="opcode">The event number.</param>
    /// <param name="arguments">Writes the arguments.</param>
    private void Send(uint objectId, int opcode, Action<WaylandMessageWriter> arguments)
    {
        lock (_gate)
        {
            SendLocked(objectId, opcode, arguments);
        }
    }

    /// <summary>Sends an event of an object while the lock is held.</summary>
    /// <param name="objectId">The object.</param>
    /// <param name="opcode">The event.</param>
    /// <param name="arguments">Writes the arguments.</param>
    private void SendLocked(uint objectId, int opcode, Action<WaylandMessageWriter> arguments)
    {
        _writer.Begin(objectId, opcode);
        arguments(_writer);
        _writer.End();
        _client?.Send(_writer.Written);
        _writer.Clear();
    }

    /// <summary>Waits for the window, then reads its requests until it goes away.</summary>
    private void Serve()
    {
        try
        {
            var accepted = _listener.Accept();
            var client = new WaylandTestSocket(accepted);
            lock (_gate)
            {
                _client = client;
            }

            var buffer = new byte[ReceiveCapacity];
            var filled = 0;
            while (true)
            {
                var count = client.Receive(buffer, filled);
                if (count <= 0)
                {
                    break;
                }

                filled = Process(buffer, filled + count);
            }
        }
        catch (Exception error) when (error is SocketException or ObjectDisposedException)
        {
            // The test ending is what closes the socket.
        }
    }

    /// <summary>Handles every whole request in the buffer and keeps a partial one.</summary>
    /// <param name="buffer">The bytes received.</param>
    /// <param name="length">How many bytes are in use.</param>
    /// <returns>How many bytes are left over.</returns>
    private int Process(byte[] buffer, int length)
    {
        var offset = 0;
        while (WaylandMessageReader.TryReadHeader(buffer.AsSpan(offset, length - offset), out var header))
        {
            var reader = new WaylandMessageReader(header, buffer.AsSpan(offset + WaylandHeader.Length, header.Size - WaylandHeader.Length));
            lock (_gate)
            {
                Handle(ref reader);
            }

            offset += header.Size;
        }

        buffer.AsSpan(offset, length - offset).CopyTo(buffer);
        return length - offset;
    }

    /// <summary>Reads one request, records it and answers it.</summary>
    /// <param name="reader">The request.</param>
    private void Handle(ref WaylandMessageReader reader)
    {
        var (objectId, opcode, _) = reader.Header;
        if (!_objects.TryGetValue(objectId, out var interfaceName) || FakeWaylandProtocol.Find(interfaceName, opcode) is not { } spec)
        {
            return;
        }

        string? text = null;
        uint created = 0;
        var values = new List<uint>();
        foreach (var letter in spec.Signature)
        {
            switch (letter)
            {
                case 's':
                    {
                        text = reader.ReadString();
                        break;
                    }

                case 'n':
                    {
                        created = reader.ReadUInt();
                        Register(created, spec.Created!);
                        break;
                    }

                case 'N':
                    {
                        created = reader.ReadUInt();
                        Register(created, text!);
                        break;
                    }

                case 'h':
                    {
                        values.Add(_client!.TryTakeDescriptor(out var descriptor) ? (uint)descriptor : uint.MaxValue);
                        break;
                    }

                default:
                    {
                        values.Add(reader.ReadUInt());
                        break;
                    }
            }
        }

        var request = new WaylandRequest(spec.Name, text, [.. values]);
        _requests.Add(request);
        Answer(objectId, created, request);
    }

    /// <summary>Remembers an object the window made.</summary>
    /// <param name="id">The object id.</param>
    /// <param name="interfaceName">The interface.</param>
    private void Register(uint id, string interfaceName)
    {
        _objects[id] = interfaceName;
        _latest[interfaceName] = id;
    }

    /// <summary>Answers a request the way a compositor does.</summary>
    /// <param name="objectId">The object the request was for.</param>
    /// <param name="created">The object the request made, or 0.</param>
    /// <param name="request">The request.</param>
    private void Answer(uint objectId, uint created, WaylandRequest request)
    {
        if (_options.HangsUp)
        {
            Disconnect();
            return;
        }

        if (_options.Mute)
        {
            return;
        }

        switch (request.Name)
        {
            case "wl_display.get_registry":
                {
                    SendGlobals(created);
                    break;
                }

            case "wl_display.sync":
                {
                    SendLocked(created, CallbackDone, static writer => writer.WriteUInt(0));
                    break;
                }

            case "wl_registry.bind":
                {
                    OnBound(request.Text!, created);
                    break;
                }

            case "wl_surface.attach":
                {
                    _attached = request.Values[0];
                    break;
                }

            case "wl_surface.commit":
                {
                    OnCommit();
                    break;
                }

            default:
                {
                    AnswerMore(objectId, created, request);
                    break;
                }
        }
    }

    /// <summary>Answers the requests of the optional protocols.</summary>
    /// <param name="objectId">The object the request was for.</param>
    /// <param name="created">The object the request made, or 0.</param>
    /// <param name="request">The request.</param>
    private void AnswerMore(uint objectId, uint created, WaylandRequest request)
    {
        switch (request.Name)
        {
            case "zxdg_toplevel_decoration_v1.set_mode":
                {
                    SendLocked(objectId, DecorationConfigure, static writer => writer.WriteUInt(ServerSide));
                    break;
                }

            case "zxdg_exporter_v2.export_toplevel":
                {
                    SendLocked(created, ExportedHandle, static writer => writer.WriteString("exported-handle"));
                    break;
                }

            case "xdg_activation_token_v1.commit":
                {
                    if (_options.EmptyActivationToken)
                    {
                        SendLocked(objectId, 0, static writer => writer.WriteUInt(0));
                    }
                    else
                    {
                        SendLocked(objectId, 0, static writer => writer.WriteString(GrantedToken));
                    }

                    break;
                }

            case "wl_data_offer.receive":
                {
                    WriteAndClose((int)request.Values[0], objectId == _dragOffer ? Encoding.UTF8.GetBytes(_dragText) : _selectionData);
                    break;
                }

            case "wl_shm.create_pool" or "zwp_linux_buffer_params_v1.add":
                {
                    _ = WaylandNative.Close((int)request.Values[0]);
                    break;
                }

            case "zwp_linux_buffer_params_v1.create":
                {
                    AnswerParams(objectId);
                    break;
                }
        }
    }

    /// <summary>Answers the request to make a buffer of a GPU image the way the options say.</summary>
    /// <param name="parameters">The params object.</param>
    private void AnswerParams(uint parameters)
    {
        if (_options.DmabufAnswer == FakeDmabufAnswer.Created)
        {
            var buffer = _nextServerObject++;
            _objects[buffer] = "wl_buffer";
            SendLocked(parameters, ParamsCreated, writer => writer.WriteUInt(buffer));
        }
        else if (_options.DmabufAnswer == FakeDmabufAnswer.Failed)
        {
            SendLocked(parameters, ParamsFailed, static _ => { });
        }
    }

    /// <summary>Sends the globals the options turn on.</summary>
    /// <param name="registry">The registry object.</param>
    private void SendGlobals(uint registry)
    {
        for (var i = 0; i < GlobalNames.Length; i++)
        {
            if (!Offers(GlobalNames[i]))
            {
                continue;
            }

            var name = (uint)(i + 1);
            var interfaceName = GlobalNames[i];
            var version = interfaceName == "zwp_text_input_manager_v3" ? _options.TextInputVersion : GlobalVersions[i];
            SendLocked(
                registry,
                RegistryGlobal,
                writer =>
                {
                    writer.WriteUInt(name);
                    writer.WriteString(interfaceName);
                    writer.WriteUInt(version);
                });
        }
    }

    /// <summary>Tells whether the options turn a global on.</summary>
    /// <param name="interfaceName">The interface.</param>
    /// <returns><see langword="true"/> when the compositor offers it.</returns>
    private bool Offers(string interfaceName) => interfaceName switch
    {
        "xdg_wm_base" => _options.HasShell,
        "wl_seat" => _options.HasSeat,
        "wl_output" => _options.HasOutput,
        "wl_data_device_manager" => _options.HasDataDevice,
        "zxdg_exporter_v2" => _options.HasExporter,
        "wp_fractional_scale_manager_v1" or "wp_viewporter" => _options.HasFractionalScale,
        "zxdg_decoration_manager_v1" => _options.HasDecoration,
        "wp_cursor_shape_manager_v1" => _options.HasCursorShapes,
        "zwp_linux_dmabuf_v1" => _options.HasDmabuf,
        "zwp_text_input_manager_v3" => _options.HasTextInput,
        "xdg_activation_v1" => _options.HasActivation,
        "xdg_toplevel_icon_manager_v1" => _options.HasToplevelIcon,
        _ => true,
    };

    /// <summary>Sends what a compositor says right after a global is bound.</summary>
    /// <param name="interfaceName">The interface that was bound.</param>
    /// <param name="id">The object made for it.</param>
    private void OnBound(string interfaceName, uint id)
    {
        if (interfaceName == "wl_seat")
        {
            SendLocked(id, SeatCapabilities, static writer => writer.WriteUInt(PointerAndKeyboard));
        }
        else if (interfaceName == "wl_output")
        {
            SendLocked(id, OutputScale, static writer => writer.WriteInt(1));
        }
        else if (interfaceName == "zwp_linux_dmabuf_v1")
        {
            var linear = _options.DmabufLinear;
            SendLocked(
                id,
                DmabufModifier,
                writer =>
                {
                    writer.WriteUInt(Xrgb8888);
                    writer.WriteUInt(linear ? 0U : 1U);
                    writer.WriteUInt(0);
                });
        }
    }

    /// <summary>Handles a commit: the first one shows the window, and later ones free the buffer the frame was in.</summary>
    private void OnCommit()
    {
        if (!_configured && _latest.ContainsKey(ToplevelInterface))
        {
            _configured = true;

            // Sent ahead of the configure, so the window reads the close while it is still waiting to be configured.
            if (_options.ClosesWhileOpening)
            {
                SendLocked(_latest[ToplevelInterface], ToplevelClose, static _ => { });
            }

            Configure(_options.Width, _options.Height, []);
            return;
        }

        if (_attached == 0 || _options.KeepBuffers)
        {
            return;
        }

        var buffer = _attached;
        _attached = 0;
        SendLocked(buffer, BufferRelease, static _ => { });
    }

    /// <summary>Sends a toplevel configure and the surface configure that follows it.</summary>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="states">The states.</param>
    private void Configure(int width, int height, uint[] states)
    {
        SendLocked(
            _latest.GetValueOrDefault(ToplevelInterface),
            ToplevelConfigure,
            writer =>
            {
                writer.WriteInt(width);
                writer.WriteInt(height);
                writer.WriteUInt((uint)(states.Length * StateBytes));
                WriteUInts(writer, states);
            });
        var serial = ++_serial;
        SendLocked(_latest.GetValueOrDefault("xdg_surface"), XdgSurfaceConfigure, writer => writer.WriteUInt(serial));
    }
}
