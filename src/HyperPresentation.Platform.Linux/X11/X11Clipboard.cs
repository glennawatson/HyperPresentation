// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>
/// The window's side of the X11 clipboard. A selection has no store: the owner answers each application that asks for it, and a paste
/// waits a short while for the owner to answer.
/// </summary>
/// <param name="display">The display.</param>
/// <param name="window">The window that owns the selection.</param>
/// <param name="atoms">The atoms the clipboard uses.</param>
[DebuggerDisplay("X11Clipboard: owned {_payload}")]
public sealed class X11Clipboard(nint display, nint window, X11ClipboardAtoms atoms)
{
    /// <summary>The XEvent type of a lost selection.</summary>
    public static readonly int SelectionClearType = 29;

    /// <summary>The XEvent type of a request for the selection.</summary>
    public static readonly int SelectionRequestType = 30;

    /// <summary>The offset of the property in XSelectionEvent.</summary>
    private const int NotifyPropertyOffset = 56;

    /// <summary>The XEvent type of the answer to a request.</summary>
    private const int SelectionNotifyType = 31;

    /// <summary>The size of a pollfd in bytes.</summary>
    private const int PollSize = 8;

    /// <summary>The poll event for data to read.</summary>
    private const short PollIn = 1;

    /// <summary>How many times the answer to a paste is looked for.</summary>
    private const int PasteTries = 25;

    /// <summary>How long each look waits for the server, in milliseconds. Together the tries give the owner half a second.</summary>
    private const int PasteWaitMilliseconds = 20;

    /// <summary>The kind text is offered and asked for as.</summary>
    private const string TextType = "UTF8_STRING";

    /// <summary>Hands over data too large for one request.</summary>
    private readonly X11IncrementalSends _sends = new(display, window);

    /// <summary>What this window offers, or <see langword="null"/> while another application owns the clipboard.</summary>
    private SelectionPayload? _payload;

    /// <summary>Gets the data offered, or <see langword="null"/> when another application has the clipboard.</summary>
    internal SelectionPayload? Payload => _payload;

    /// <summary>Takes the clipboard with new text.</summary>
    /// <param name="text">The text.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SetText(string text) => SetPayload(TextPayload(text));

    /// <summary>Takes the clipboard with data of one or more kinds.</summary>
    /// <param name="payload">The data.</param>
    public void SetPayload(SelectionPayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);
        _payload = payload;
        _ = NativeMethods.XSetSelectionOwner(display, (nint)atoms.Clipboard, window, 0);
        _ = NativeMethods.XFlush(display);
    }

    /// <summary>Forgets the data after another application took the clipboard.</summary>
    public void Clear() => _payload = null;

    /// <summary>Reads one kind of data on the clipboard.</summary>
    /// <param name="type">The MIME type or selection target name.</param>
    /// <returns>The bytes, or <see langword="null"/> when the clipboard holds none of that kind or its owner does not answer in time.</returns>
    public byte[]? Read(string type) => _payload is not null ? _payload.Find(type) : Convert(X11Selections.Atom(display, type));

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

    /// <summary>Reads the text on the clipboard. The owning application is asked and given a short time to answer.</summary>
    /// <returns>The text, or <see langword="null"/> when the clipboard holds no text or its owner does not answer in time.</returns>
    public string? GetText()
    {
        // The window itself owning the clipboard, asking the server would only bring the request back here.
        var bytes = _payload is not null ? _payload.Find(TextType) : Convert((nint)atoms.Utf8String);
        return bytes is null ? null : Encoding.UTF8.GetString(bytes);
    }

    /// <summary>Answers an application that asked for the clipboard.</summary>
    /// <param name="request">The request.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Answer(in X11SelectionRequest request) => X11Selections.Answer(display, in request, _payload, (nint)atoms.Targets, _sends);

    /// <summary>Writes the next piece of a large answer after the other application deleted the property.</summary>
    /// <param name="requestor">The application's window.</param>
    /// <param name="property">The property deleted.</param>
    /// <returns><see langword="true"/> when the property belonged to an answer under way.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Continue(nint requestor, nint property) => _sends.Continue(requestor, property);

    /// <summary>Makes the offer of a piece of text.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The offer.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static SelectionPayload TextPayload(string text) => new([new(TextType, Encoding.UTF8.GetBytes(text))]);

    /// <summary>Keeps data to offer on the next connection, as this one has gone.</summary>
    /// <param name="payload">The data.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Keep(SelectionPayload payload) => _payload = payload;

    /// <summary>Offers again what was offered on an earlier connection, unless another application has the clipboard since.</summary>
    /// <param name="payload">The data, or <see langword="null"/>.</param>
    /// <param name="lost">The window of the earlier connection, which still owns the clipboard until the server notices its connection has gone.</param>
    internal void Restore(SelectionPayload? payload, nint lost)
    {
        if (payload is null)
        {
            return;
        }

        var owner = NativeMethods.XGetSelectionOwner(display, (nint)atoms.Clipboard);
        if (owner == 0 || owner == lost)
        {
            SetPayload(payload);
        }
    }

    /// <summary>Answers a request from the bytes of the X event.</summary>
    /// <param name="raw">The XSelectionRequestEvent bytes, 192 of them.</param>
    /// <returns><see langword="true"/> when the bytes held a request and it was answered.</returns>
    /// <remarks>Internal: it works from Xlib's own event bytes, which the code that reads the event queue holds. <see cref="Answer(in X11SelectionRequest)"/> is the public form.</remarks>
    internal bool Answer(ReadOnlySpan<byte> raw)
    {
        if (!X11EventBytes.TryReadSelectionRequest(raw, out var request))
        {
            return false;
        }

        Answer(in request);
        return true;
    }

    /// <summary>Asks the owner of the clipboard for one kind of data and waits a short time for it.</summary>
    /// <param name="target">The atom of the kind.</param>
    /// <returns>The bytes, or <see langword="null"/>.</returns>
    private byte[]? Convert(nint target)
    {
        // What an abandoned paste left behind is cleared, so it cannot be taken for this one's answer.
        _ = X11Property.Read(display, window, (nint)atoms.Paste, X11IncrementalReceive.MostBytes, true, 0);
        _ = NativeMethods.XConvertSelection(display, (nint)atoms.Clipboard, target, (nint)atoms.Paste, window, 0);
        _ = NativeMethods.XFlush(display);
        Span<byte> notify = stackalloc byte[X11EventBytes.XEventSize];
        Span<byte> wait = stackalloc byte[PollSize];
        wait.Clear();
        MemoryMarshal.Write(wait, NativeMethods.XConnectionNumber(display));
        MemoryMarshal.Write(wait[sizeof(int)..], PollIn);
        for (var tries = 0; tries < PasteTries; tries++)
        {
            if (NativeMethods.XCheckTypedWindowEvent(display, window, SelectionNotifyType, notify) != 0)
            {
                return MemoryMarshal.Read<nint>(notify[NotifyPropertyOffset..]) == 0 ? null : ReadPasted();
            }

            // Only the answer is taken from the queue, so key and pointer events that arrive meanwhile wait for the next pump.
            _ = Wayland.NativeMethods.Poll(wait, 1, PasteWaitMilliseconds);
        }

        return null;
    }

    /// <summary>Reads and removes the property another application wrote the pasted data into, taking its pieces when it sends them.</summary>
    /// <returns>The bytes, or <see langword="null"/> when the property is not bytes.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private byte[]? ReadPasted() => X11IncrementalReceive.Read(display, window, (nint)atoms.Paste, null);
}
