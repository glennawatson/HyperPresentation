// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Platform.Linux.Wayland;

/// <summary>
/// The window's side of the Wayland clipboard and drag and drop. The window offers text, files or a picture as a data source, and writes
/// the kind an application asks for into a pipe. It reads what other applications offer the same way.
/// </summary>
/// <param name="connection">The compositor connection.</param>
/// <remarks>Source: the core protocol interfaces <c>wl_data_device_manager</c> version 3, <c>wl_data_device</c>, <c>wl_data_source</c> and <c>wl_data_offer</c>.</remarks>
[DebuggerDisplay("WaylandClipboard: {_sources.Count} sources")]
public sealed class WaylandClipboard(WaylandConnection connection) : IDisposable
{
    /// <summary>The ends of a pipe.</summary>
    private const int PipeEnds = 2;

    /// <summary>The O_CLOEXEC flag, so a program the app starts does not inherit the pipe.</summary>
    private const int CloseOnExec = 0x80000;

    /// <summary>The size of a pollfd in bytes.</summary>
    private const int PollSize = 8;

    /// <summary>The poll event for data to read.</summary>
    private const short PollIn = 1;

    /// <summary>How long the owner of the clipboard has to write each piece of data, in milliseconds.</summary>
    private const int PasteWaitMilliseconds = 500;

    /// <summary>The longest a whole transfer may take, so a program that reads or writes a little at a time cannot hold the window.</summary>
    private const int TransferMilliseconds = 10_000;

    /// <summary>The poll event for room to write.</summary>
    private const short PollOut = 4;

    /// <summary>The bytes read from the pipe at a time.</summary>
    private const int ChunkSize = 4096;

    /// <summary>The most pasted data read: sixty four megabytes, enough for a large picture.</summary>
    private const int MaxPasteBytes = 64 << 20;

    /// <summary>What each data source that is still alive offers. A source stays until the compositor cancels or finishes it.</summary>
    private readonly Dictionary<uint, SelectionPayload> _sources = [];

    /// <summary>The kinds the offer being described has.</summary>
    private readonly List<string> _describedTypes = [];

    /// <summary>Carries the files dropped on the window, when the window's thread reads the events.</summary>
    private readonly Signal<string[]> _drops = new();

    /// <summary>Carries the files of each drop with the place they were dropped.</summary>
    private readonly Signal<DroppedFiles> _dropped = new();

    /// <summary>The wl_data_device_manager, or 0 when the compositor has none.</summary>
    private uint _manager;

    /// <summary>The wl_data_device of the seat.</summary>
    private uint _device;

    /// <summary>The wl_data_offer the compositor is describing, before it says what the offer is for.</summary>
    private uint _described;

    /// <summary>The wl_data_offer that is the clipboard now, or 0 when the clipboard is empty.</summary>
    private uint _selection;

    /// <summary>The kinds the clipboard offer has.</summary>
    private string[] _selectionTypes = [];

    /// <summary>The data source that is this window's clipboard, or 0 when another application owns it.</summary>
    private uint _clipboardSource;

    /// <summary>The offer of the drag that is over the window, or 0 when none is.</summary>
    private uint _dragOffer;

    /// <summary>Whether the drag over the window offers files.</summary>
    private bool _dragHasFiles;

    /// <summary>Gets the files dropped on the window, one list for each drop.</summary>
    public IObservable<string[]> Drops => _drops;

    /// <summary>Gets the files dropped on the window with the place they were dropped, one value for each drop.</summary>
    public IObservable<DroppedFiles> Dropped => _dropped;

    /// <summary>Gets or sets the device pixels of one logical unit, which the window keeps up to date so a drop's place is in device pixels.</summary>
    public double Scale { get; set; } = 1;

    /// <summary>Gets the left place of the last drag over the window, in the surface's logical units from its left.</summary>
    public double DragX { get; private set; }

    /// <summary>Gets the top place of the last drag over the window, in the surface's logical units from its top.</summary>
    public double DragY { get; private set; }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose()
    {
        _drops.Dispose();
        _dropped.Dispose();
    }

    /// <summary>Starts the clipboard for a seat.</summary>
    /// <param name="manager">The bound wl_data_device_manager.</param>
    /// <param name="seat">The bound wl_seat.</param>
    public void Attach(uint manager, uint seat)
    {
        _manager = manager;
        _device = connection.NewId();
        var writer = connection.Writer;
        writer.Begin(manager, WaylandProtocol.ManagerGetDataDevice);
        writer.WriteUInt(_device);
        writer.WriteUInt(seat);
        writer.End();
        connection.Flush();
    }

    /// <summary>Offers data as the clipboard.</summary>
    /// <param name="payload">What to offer.</param>
    /// <param name="serial">The serial of the input event that caused the copy, which the compositor checks.</param>
    /// <returns><see langword="true"/> when there is a seat to copy through.</returns>
    public bool SetSelection(SelectionPayload payload, uint serial)
    {
        ArgumentNullException.ThrowIfNull(payload);
        if (_device == 0)
        {
            return false;
        }

        _clipboardSource = CreateSource(payload);
        var writer = connection.Writer;
        writer.Begin(_device, WaylandProtocol.DataDeviceSetSelection);
        writer.WriteUInt(_clipboardSource);
        writer.WriteUInt(serial);
        writer.End();
        connection.Flush();
        return true;
    }

    /// <summary>Starts dragging data out of the window.</summary>
    /// <param name="payload">What to offer to the application dropped on.</param>
    /// <param name="surface">The surface the drag starts on.</param>
    /// <param name="serial">The serial of the pointer press that started the drag, which the compositor checks.</param>
    /// <returns><see langword="true"/> when there is a seat to drag with.</returns>
    /// <remarks>Source: <c>wl_data_device.start_drag</c> with no icon surface, and <c>wl_data_source.set_actions</c> (version 3) to say the files are copied.</remarks>
    public bool StartDrag(SelectionPayload payload, uint surface, uint serial)
    {
        ArgumentNullException.ThrowIfNull(payload);
        if (_device == 0 || serial == 0)
        {
            return false;
        }

        var source = CreateSource(payload);
        var writer = connection.Writer;
        writer.Begin(source, WaylandProtocol.DataSourceSetActions);
        writer.WriteUInt(WaylandProtocol.CopyAction);
        writer.End();
        writer.Begin(_device, WaylandProtocol.DataDeviceStartDrag);
        writer.WriteUInt(source);
        writer.WriteUInt(surface);
        writer.WriteUInt(0);
        writer.WriteUInt(serial);
        writer.End();
        connection.Flush();
        return true;
    }

    /// <summary>Handles an event when it is for one of the clipboard's objects.</summary>
    /// <param name="objectId">The object the event is for, never 0, so objects the clipboard has not made match nothing.</param>
    /// <param name="opcode">The event.</param>
    /// <param name="reader">The event arguments.</param>
    /// <returns><see langword="true"/> when the event was the clipboard's.</returns>
    public bool TryHandle(uint objectId, int opcode, ref WaylandMessageReader reader)
    {
        if (objectId == _device)
        {
            HandleDevice(opcode, ref reader);
            return true;
        }

        if (_sources.ContainsKey(objectId))
        {
            HandleSource(objectId, opcode, ref reader);
            return true;
        }

        if (objectId != _described)
        {
            return objectId == _selection;
        }

        // Each offer event names one kind of data.
        if (opcode == WaylandProtocol.DataOfferOffer && reader.ReadString() is { } type)
        {
            _describedTypes.Add(type);
        }

        return true;
    }

    /// <summary>Reads one kind of data on the clipboard. The owning application is given a short time to write it.</summary>
    /// <param name="type">The MIME type.</param>
    /// <returns>The bytes, or <see langword="null"/> when the clipboard holds none of that kind or its owner does not answer in time.</returns>
    public byte[]? Read(string type)
    {
        if (_clipboardSource != 0)
        {
            // The window itself owns the clipboard, and it cannot answer its own request while it waits for the answer.
            return _sources[_clipboardSource].Find(type);
        }

        return _selection == 0 || Array.IndexOf(_selectionTypes, type) < 0 ? null : Receive(_selection, type);
    }

    /// <summary>Reads the text on the clipboard.</summary>
    /// <returns>The text, or <see langword="null"/> when the clipboard holds no text or its owner does not answer in time.</returns>
    public string? GetText() => Read(SelectionPayload.PreferredTextType) is { } bytes ? Encoding.UTF8.GetString(bytes) : null;

    /// <summary>Reads the files on the clipboard.</summary>
    /// <returns>The paths, or <see langword="null"/> when the clipboard holds no files.</returns>
    public string[]? GetFiles()
    {
        if (Read(FileUris.ListType) is not { } bytes)
        {
            return null;
        }

        var paths = FileUris.PathsOf(Encoding.UTF8.GetString(bytes));
        return paths.Length == 0 ? null : paths;
    }

    /// <summary>Reads a pipe to its end, giving up when nothing arrives for a while.</summary>
    /// <param name="descriptor">The read end.</param>
    /// <param name="most">The bytes after which no more are read.</param>
    /// <returns>The bytes read, or <see langword="null"/> when none arrived.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static byte[]? ReadPipe(int descriptor, int most) => ReadPipe(descriptor, most, TransferMilliseconds);

    /// <summary>Reads a pipe to its end, giving up when nothing arrives for a while or the whole read takes too long.</summary>
    /// <param name="descriptor">The read end.</param>
    /// <param name="most">The bytes after which no more are read.</param>
    /// <param name="total">The longest the whole read may take, in milliseconds.</param>
    /// <returns>The bytes read, or <see langword="null"/> when none arrived.</returns>
    internal static byte[]? ReadPipe(int descriptor, int most, int total)
    {
        var end = Environment.TickCount64 + total;
        Span<byte> wait = stackalloc byte[PollSize];
        wait.Clear();
        MemoryMarshal.Write(wait, descriptor);
        MemoryMarshal.Write(wait[sizeof(int)..], PollIn);
        Span<byte> chunk = stackalloc byte[ChunkSize];
        using var all = new MemoryStream();
        while (all.Length < most && Environment.TickCount64 < end && NativeMethods.Poll(wait, 1, (int)Math.Min(PasteWaitMilliseconds, Math.Max(0, end - Environment.TickCount64))) > 0)
        {
            var count = NativeMethods.Read(descriptor, chunk, ChunkSize);
            if (count <= 0)
            {
                break;
            }

            all.Write(chunk[..(int)count]);
        }

        return all.Length == 0 ? null : all.ToArray();
    }

    /// <summary>Writes data into the pipe an application reads it from, then closes the pipe.</summary>
    /// <param name="descriptor">The write end of the pipe.</param>
    /// <param name="data">The data, or <see langword="null"/> for a kind that was not offered.</param>
    /// <param name="total">The longest the application may take to read it all, in milliseconds.</param>
    internal static void Write(int descriptor, byte[]? data, int total)
    {
        Span<byte> wait = stackalloc byte[PollSize];
        wait.Clear();
        MemoryMarshal.Write(wait, descriptor);
        MemoryMarshal.Write(wait[sizeof(int)..], PollOut);
        var end = Environment.TickCount64 + total;
        nint count = 0;
        for (var written = 0; data is not null && written < data.Length; written += (int)count)
        {
            // A blocking write of more than the pipe has room for never returns when the application does not read, so it waits for room first.
            var ready = NativeMethods.Poll(wait, 1, (int)Math.Max(0, end - Environment.TickCount64));
            count = ready > 0 ? NativeMethods.Write(descriptor, data.AsSpan(written), (nuint)Math.Min(ChunkSize, data.Length - written)) : 0;
            if (count <= 0)
            {
                // The application stopped reading, so the rest has nowhere to go.
                break;
            }
        }

        _ = NativeMethods.Close(descriptor);
    }

    /// <summary>Asks the owner of an offer for data, through a pipe opened in a given way.</summary>
    /// <param name="offer">The offer.</param>
    /// <param name="type">The kind of data.</param>
    /// <param name="pipeFlags">The flags the pipe is opened with.</param>
    /// <returns>The data, or <see langword="null"/> when none arrived.</returns>
    internal byte[]? Receive(uint offer, string type, int pipeFlags)
    {
        Span<int> ends = stackalloc int[PipeEnds];

        // A pipe fails only when the process is out of descriptors; the data is then let go, like data that never arrives.
        if (NativeMethods.Pipe(ends, pipeFlags) != 0)
        {
            return null;
        }

        var writer = connection.Writer;
        writer.Begin(offer, WaylandProtocol.DataOfferReceive);
        writer.WriteString(type);
        writer.End();
        connection.FlushWithDescriptor(ends[1]);

        // The compositor hands the write end to the owner. This copy is closed so the read ends when the owner has written.
        _ = NativeMethods.Close(ends[1]);
        var data = ReadPipe(ends[0], MaxPasteBytes);
        _ = NativeMethods.Close(ends[0]);
        return data;
    }

    /// <summary>Tells whether a data device event is a step of a drag.</summary>
    /// <param name="opcode">The event.</param>
    /// <returns><see langword="true"/> for enter, leave, motion and drop.</returns>
    private static bool IsDragStep(int opcode) =>
        opcode is WaylandProtocol.DataDeviceEnter or WaylandProtocol.DataDeviceLeave or WaylandProtocol.DataDeviceDrop or WaylandProtocol.DataDeviceMotion;

    /// <summary>Makes a data source that offers a payload.</summary>
    /// <param name="payload">The payload.</param>
    /// <returns>The source's object number.</returns>
    private uint CreateSource(SelectionPayload payload)
    {
        var source = connection.NewId();
        _sources[source] = payload;
        var writer = connection.Writer;
        writer.Begin(_manager, WaylandProtocol.ManagerCreateDataSource);
        writer.WriteUInt(source);
        writer.End();
        foreach (var entry in payload.Entries)
        {
            writer.Begin(source, WaylandProtocol.DataSourceOffer);
            writer.WriteString(entry.Type);
            writer.End();
        }

        return source;
    }

    /// <summary>Asks the owner of an offer to write one kind of data, and reads it.</summary>
    /// <param name="offer">The wl_data_offer.</param>
    /// <param name="type">The MIME type.</param>
    /// <returns>The bytes, or <see langword="null"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private byte[]? Receive(uint offer, string type) => Receive(offer, type, CloseOnExec);

    /// <summary>Handles an event of the data device: a new offer being described, or the offer that is now the clipboard.</summary>
    /// <param name="opcode">The event.</param>
    /// <param name="reader">The event arguments.</param>
    private void HandleDevice(int opcode, ref WaylandMessageReader reader)
    {
        if (IsDragStep(opcode))
        {
            HandleDrag(opcode, ref reader);
            return;
        }

        if (opcode == WaylandProtocol.DataDeviceDataOffer)
        {
            // An offer that was described and never became the clipboard, as a drag is, is let go.
            Destroy(_described == _selection ? 0 : _described);
            _described = reader.ReadUInt();
            _describedTypes.Clear();
            return;
        }

        if (opcode != WaylandProtocol.DataDeviceSelection)
        {
            return;
        }

        var selection = reader.ReadUInt();
        Destroy(_selection == selection ? 0 : _selection);
        _selection = selection;
        _selectionTypes = selection != 0 && selection == _described ? [.. _describedTypes] : [];
        _described = 0;
    }

    /// <summary>Handles a drag of files over the window: takes the drag when it offers files, and reads the files when they are dropped.</summary>
    /// <param name="opcode">The event.</param>
    /// <param name="reader">The event's values.</param>
    private void HandleDrag(int opcode, ref WaylandMessageReader reader)
    {
        if (opcode == WaylandProtocol.DataDeviceEnter)
        {
            var serial = reader.ReadUInt();

            // The whole window takes dropped files; where in it is kept for the drop's position.
            _ = reader.ReadUInt();
            DragX = reader.ReadFixed();
            DragY = reader.ReadFixed();
            Enter(serial, reader.ReadUInt());
            return;
        }

        if (opcode == WaylandProtocol.DataDeviceMotion)
        {
            // wl_data_device.motion (version 1): time, then the pointer's place in the surface as fixed point numbers.
            _ = reader.ReadUInt();
            DragX = reader.ReadFixed();
            DragY = reader.ReadFixed();
            return;
        }

        if (opcode == WaylandProtocol.DataDeviceDrop)
        {
            Drop();
            return;
        }

        Destroy(_dragOffer);
        _dragOffer = 0;
    }

    /// <summary>Takes a drag over the window: says the window takes files, and that it copies them.</summary>
    /// <param name="serial">The serial of the event.</param>
    /// <param name="offer">The offer that describes the drag.</param>
    private void Enter(uint serial, uint offer)
    {
        _dragOffer = offer;
        _dragHasFiles = offer != 0 && offer == _described && _describedTypes.Contains(FileUris.ListType);
        _described = 0;
        if (!_dragHasFiles)
        {
            return;
        }

        var writer = connection.Writer;
        writer.Begin(offer, WaylandProtocol.DataOfferAccept);
        writer.WriteUInt(serial);
        writer.WriteString(FileUris.ListType);
        writer.End();
        writer.Begin(offer, WaylandProtocol.DataOfferSetActions);
        writer.WriteUInt(WaylandProtocol.CopyAction);
        writer.WriteUInt(WaylandProtocol.CopyAction);
        writer.End();
        connection.Flush();
    }

    /// <summary>Reads the files of a drop, tells the source the drop is done with and publishes the files.</summary>
    private void Drop()
    {
        var offer = _dragOffer;
        if (offer == 0 || !_dragHasFiles)
        {
            return;
        }

        var list = Receive(offer, FileUris.ListType);
        connection.Writer.Begin(offer, WaylandProtocol.DataOfferFinish);
        connection.Writer.End();
        Destroy(offer);
        _dragOffer = 0;
        Publish(FileUris.PathsOf(list is null ? string.Empty : Encoding.UTF8.GetString(list)));
    }

    /// <summary>Publishes the files of a drop with the place of the last drag, unless the drop held no files.</summary>
    /// <param name="paths">The files.</param>
    private void Publish(string[] paths)
    {
        if (paths.Length == 0)
        {
            return;
        }

        _drops.OnNext(paths);
        _dropped.OnNext(new(paths, WaylandDropPositions.Of(DragX, DragY, Scale)));
    }

    /// <summary>Lets go of an offer, so offers do not pile up.</summary>
    /// <param name="offer">The wl_data_offer, or 0 for none.</param>
    private void Destroy(uint offer)
    {
        if (offer == 0)
        {
            return;
        }

        connection.Writer.Begin(offer, WaylandProtocol.DataOfferDestroy);
        connection.Writer.End();
        connection.Flush();
    }

    /// <summary>Handles an event of a data source: a request for data, or the end of the source.</summary>
    /// <param name="source">The wl_data_source.</param>
    /// <param name="opcode">The event.</param>
    /// <param name="reader">The event arguments.</param>
    private void HandleSource(uint source, int opcode, ref WaylandMessageReader reader)
    {
        if (opcode == WaylandProtocol.DataSourceSend)
        {
            // A request with no kind still has its pipe taken and closed, so the descriptor queue stays in step.
            var type = reader.Header.Size > WaylandHeader.Length ? reader.ReadString() : null;
            if (connection.TryTakeDescriptor(out var descriptor))
            {
                Write(descriptor, _sources[source].Find(type), TransferMilliseconds);
            }

            return;
        }

        if (opcode != WaylandProtocol.DataSourceCancelled && opcode != WaylandProtocol.DataSourceDndFinished)
        {
            return;
        }

        _ = _sources.Remove(source);
        _clipboardSource = _clipboardSource == source ? 0 : _clipboardSource;
        connection.Writer.Begin(source, WaylandProtocol.DataSourceDestroy);
        connection.Writer.End();
        connection.Flush();
    }
}
