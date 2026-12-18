// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>
/// The window's connection to the X input method: it lets the method see every event first, takes the text the user commits, and tells the
/// method where the text cursor is.
/// </summary>
/// <remarks>
/// Source: Xlib, the X Input Method functions of X11R7 (<c>XOpenIM</c>, <c>XCreateIC</c>, <c>XFilterEvent</c>, <c>Xutf8LookupString</c>). The method
/// shows the text it is building itself, at the spot the window gives (over the spot, <c>XIMPreeditPosition</c>), so the window publishes no preedit on X11.
/// A method that cannot do that is asked for its own window (<c>XIMPreeditNothing</c>).
/// </remarks>
[DebuggerDisplay("X11InputMethod: open {IsOpen}")]
public sealed class X11InputMethod : IDisposable
{
    /// <summary>The input style where the client draws the preedit the method's callbacks describe, and no status.</summary>
    private const nint Callbacks = 0x0002 | 0x0400;

    /// <summary>The values of an XIMCallback: the client data and the procedure.</summary>
    private const int CallbackValues = 2;

    /// <summary>The number of preedit callbacks.</summary>
    private const int CallbackCount = 4;

    /// <summary>The input style where the method draws the preedit at a spot the client names, and no status.</summary>
    private const nint OverTheSpot = 0x0004 | 0x0400;

    /// <summary>The input style where the method uses a window of its own, and no status.</summary>
    private const nint RootWindow = 0x0008 | 0x0400;

    /// <summary>The LC_CTYPE category of setlocale.</summary>
    private const int LocaleCharacterType = 0;

    /// <summary>The status of a lookup whose text did not fit.</summary>
    private const int BufferOverflow = -1;

    /// <summary>The status of a lookup that returned text only.</summary>
    private const int LookupChars = 2;

    /// <summary>The status of a lookup that returned text and a key symbol.</summary>
    private const int LookupBoth = 4;

    /// <summary>The room for the text of one key press before a larger buffer is taken.</summary>
    private const int TextRoom = 64;

    /// <summary>The offset of the sent-by-another-program flag in an XKeyEvent.</summary>
    private const int InputSentOffset = 16;

    /// <summary>The offset of the key code in an XKeyEvent.</summary>
    private const int InputKeyCodeOffset = 84;

    /// <summary>The offset of x in an XKeyEvent.</summary>
    private const int InputXOffset = 64;

    /// <summary>The offset of y in an XKeyEvent.</summary>
    private const int InputYOffset = 68;

    /// <summary>The offset of the modifier state in an XKeyEvent.</summary>
    private const int InputStateOffset = 80;

    /// <summary>The first character that is text rather than a control code.</summary>
    private const int FirstPrinting = 0x20;

    /// <summary>The delete control code.</summary>
    private const int Delete = 0x7F;

    /// <summary>The XEvent type of a key press.</summary>
    private const int KeyPressType = 2;

    /// <summary>The XEvent type of a key release.</summary>
    private const int KeyReleaseType = 3;

    /// <summary>The key symbol of Escape.</summary>
    private const nuint EscapeSymbol = 0xFF1B;

    /// <summary>The input method and the window's input context.</summary>
    private readonly X11InputMethodHandle _handle = new(0);

    /// <summary>The text being composed, from the method's callbacks.</summary>
    private readonly X11Preedit _preedit = new();

    /// <summary>Takes the keys past a method that swallows them.</summary>
    private readonly X11EscapeHatch _hatch = new();

    /// <summary>Whether the method takes the spot of the text cursor.</summary>
    private readonly bool _takesSpot;

    /// <summary>The connection, told of the calls that may wait for the input method.</summary>
    private readonly X11Link _link;

    /// <summary>Initializes a new instance of the <see cref="X11InputMethod"/> class and opens the input method for a window.</summary>
    /// <param name="display">The display.</param>
    /// <param name="window">The window.</param>
    public X11InputMethod(nint display, nint window)
        : this(display, window, new X11Link(false))
    {
    }

    /// <summary>Initializes a new instance of the <see cref="X11InputMethod"/> class over a method the caller opens.</summary>
    /// <param name="open">Opens the input method of a display, giving 0 when there is none.</param>
    /// <param name="display">The display.</param>
    /// <param name="window">The window that takes text.</param>
    internal X11InputMethod(Func<nint, nint> open, nint display, nint window)
        : this(open, display, window, new X11Link(false))
    {
    }

    /// <summary>Initializes a new instance of the <see cref="X11InputMethod"/> class for a watched window.</summary>
    /// <param name="display">The display.</param>
    /// <param name="window">The window.</param>
    /// <param name="link">The window\x27s connection.</param>
    internal X11InputMethod(nint display, nint window, X11Link link)
        : this(OpenMethod, display, window, link)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="X11InputMethod"/> class.</summary>
    /// <param name="open">Opens the input method.</param>
    /// <param name="display">The display.</param>
    /// <param name="window">The window.</param>
    /// <param name="link">The window\x27s connection.</param>
    private X11InputMethod(Func<nint, nint> open, nint display, nint window, X11Link link)
    {
        _link = link;
        link.EnterInput();
        var method = open(display);
        if (method == 0)
        {
            link.LeaveInput();
            return;
        }

        _handle = new(method);

        // The window draws the composition itself; only a method that cannot describe it draws its own.
        _handle.Context = CreateCallbackContext(window);
        DrawsInWindow = _handle.Context != 0;
        if (_handle.Context == 0)
        {
            _handle.Context = CreateContext(window, OverTheSpot);
        }

        _takesSpot = _handle.Context != 0;
        if (_handle.Context == 0)
        {
            _handle.Context = CreateContext(window, RootWindow);
        }

        link.LeaveInput();
    }

    /// <summary>Gets a value indicating whether an input method is connected.</summary>
    public bool IsOpen => _handle.Context != 0 && !_link.IsInputAbandoned;

    /// <summary>Gets a value indicating whether the method describes the composition for the window to draw.</summary>
    public bool DrawsInWindow { get; }

    /// <summary>Gets the text being composed. A composition with empty text means it ended.</summary>
    public IObservable<TextComposition> Compositions => _preedit.Compositions;

    /// <inheritdoc/>
    public void Dispose()
    {
        // A method that stopped answering, or whose connection is lost, is left behind, as closing it waits for it.
        if (_link.IsInputAbandoned || _link.IsLost)
        {
            _handle.SetHandleAsInvalid();
        }

        _link.EnterInput();
        _handle.Dispose();
        _link.LeaveInput();
        _preedit.Dispose();
    }

    /// <summary>Publishes the composition when the method's callbacks changed it.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void PublishComposition() => _preedit.Publish();

    /// <summary>Tells the method the window gained or lost the keyboard focus.</summary>
    /// <param name="focused">Whether the window has the focus.</param>
    public void SetFocus(bool focused)
    {
        if (!IsOpen)
        {
            return;
        }

        // Coming back to the window gives the method another try.
        if (focused)
        {
            _hatch.Close();
        }

        SetInputFocus(focused);
    }

    /// <summary>Places the method's text where the text cursor is.</summary>
    /// <param name="x">Pixels from the left of the window.</param>
    /// <param name="y">Pixels from the top of the window.</param>
    /// <returns><see langword="true"/> when the method was given the spot.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool SetSpot(int x, int y) => TryMoveSpot(x, y);

    /// <summary>Publishes each character of committed UTF-8 text, leaving out control codes.</summary>
    /// <param name="utf8">The text.</param>
    /// <param name="x">The pointer's left.</param>
    /// <param name="y">The pointer's top.</param>
    /// <param name="modifiers">The modifiers held.</param>
    /// <param name="events">Receives the events.</param>
    internal static void Report(ReadOnlySpan<byte> utf8, int x, int y, uint modifiers, IObserver<WindowEvent> events)
    {
        while (!utf8.IsEmpty)
        {
            _ = Rune.DecodeFromUtf8(utf8, out var rune, out var consumed);
            utf8 = utf8[consumed..];
            if (rune.Value >= FirstPrinting && rune.Value != Delete)
            {
                events.OnNext(new(WindowEventKind.TextInput, x, y, (uint)rune.Value, modifiers));
            }
        }
    }

    /// <summary>Ends any composition, as its connection is going.</summary>
    internal void EndComposition()
    {
        _preedit.Reset();
        _preedit.Publish();
    }

    /// <summary>Reports the text a key press types, from the input method, or from Xlib's key symbol when none is open.</summary>
    /// <param name="raw">The key press event.</param>
    /// <param name="events">Receives the text.</param>
    internal void Type(ReadOnlySpan<byte> raw, IObserver<WindowEvent> events)
    {
        if (!TryType(raw, events) && X11EventReader.TryReadText(raw, out var typed))
        {
            events.OnNext(typed);
        }
    }

    /// <summary>Lets the input method take an event, before the window looks at it.</summary>
    /// <param name="raw">The XEvent bytes.</param>
    /// <returns><see langword="true"/> when the method took the event, and the window must ignore it.</returns>
    internal bool Filter(ReadOnlySpan<byte> raw)
    {
        if (_handle.IsInvalid || _link.IsInputAbandoned)
        {
            return false;
        }

        var type = MemoryMarshal.Read<int>(raw);
        if (_hatch.IsOpen && type is KeyPressType or KeyReleaseType)
        {
            return false;
        }

        var escape = type == KeyPressType && NativeMethods.XLookupKeysym(raw, 0) == EscapeSymbol;
        _link.EnterInput();
        var taken = NativeMethods.XFilterEvent(raw, 0) != 0;
        _link.LeaveInput();
        _hatch.See(type == KeyPressType, escape, taken, _preedit.HasChanged);
        if (_hatch.IsOpen)
        {
            // The method is told to drop what it holds, and what it showed as composed goes.
            SetInputFocus(false);
            _preedit.Reset();
        }

        return taken;
    }

    /// <summary>Reads the text a key press commits, when the input method is open, and publishes each character as a typed text event.</summary>
    /// <param name="raw">The XEvent bytes of a key press.</param>
    /// <param name="events">Receives the text events.</param>
    /// <returns><see langword="true"/> when the input method is open, so the text it gives is the text the window types.</returns>
    internal bool TryType(ReadOnlySpan<byte> raw, IObserver<WindowEvent> events)
    {
        if (!IsOpen || _hatch.IsOpen)
        {
            return false;
        }

        // Key code 0 is how the method hands its own committed text back. One that another program sent has no text behind it, and Xlib's
        // local method crashes looking it up.
        if (MemoryMarshal.Read<uint>(raw[InputKeyCodeOffset..]) == 0 && MemoryMarshal.Read<int>(raw[InputSentOffset..]) != 0)
        {
            return true;
        }

        var modifiers = X11Input.ToModifiers(MemoryMarshal.Read<uint>(raw[InputStateOffset..]));
        if ((modifiers & (KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Meta)) != 0)
        {
            return true;
        }

        var x = MemoryMarshal.Read<int>(raw[InputXOffset..]);
        var y = MemoryMarshal.Read<int>(raw[InputYOffset..]);
        var buffer = ArrayPool<byte>.Shared.Rent(TextRoom);
        try
        {
            _link.EnterInput();
            var count = LookUp(raw, ref buffer);
            _link.LeaveInput();
            Report(buffer.AsSpan(0, count), x, y, (uint)modifiers, events);
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }

        return true;
    }

    /// <summary>Opens the input method of a display with the locale of the environment.</summary>
    /// <param name="display">The display.</param>
    /// <returns>The method, or 0 when there is none.</returns>
    [ExcludeFromCodeCoverage(Justification = "No test machine has a locale Xlib refuses, or a display without Xlib's built-in input method.")]
    private static nint OpenMethod(nint display)
    {
        if (NativeMethods.SetLocale(LocaleCharacterType, "\0"u8) == 0 || NativeMethods.XSupportsLocale() == 0)
        {
            return 0;
        }

        _ = NativeMethods.XSetLocaleModifiers("\0"u8);
        return NativeMethods.XOpenIM(display, 0, 0, 0);
    }

    /// <summary>Tells the method its context has or has not the keyboard.</summary>
    /// <param name="focused">Whether it has.</param>
    private void SetInputFocus(bool focused)
    {
        _link.EnterInput();
        if (focused)
        {
            NativeMethods.XSetICFocus(_handle.Context);
        }
        else
        {
            NativeMethods.XUnsetICFocus(_handle.Context);
        }

        _link.LeaveInput();
    }

    /// <summary>Makes an input context of one style for the window.</summary>
    /// <param name="window">The window.</param>
    /// <param name="style">The input style.</param>
    /// <returns>The context, or 0 when the method refused the style.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private nint CreateContext(nint window, nint style) =>
        NativeMethods.XCreateIC(_handle.Method, "inputStyle\0"u8, style, "clientWindow\0"u8, window, "focusWindow\0"u8, window, 0);

    /// <summary>Gives the input method the place its own composition is drawn at.</summary>
    /// <param name="x">The place across.</param>
    /// <param name="y">The place down.</param>
    /// <returns><see langword="true"/> when it was given.</returns>
    [ExcludeFromCodeCoverage(Justification = "Only an input method server takes a place to draw over, and no test machine runs one.")]
    private bool TryMoveSpot(int x, int y)
    {
        if (!IsOpen || !_takesSpot)
        {
            return false;
        }

        // XPoint is two 16 bit numbers.
        Span<short> spot = [(short)Math.Clamp(x, short.MinValue, short.MaxValue), (short)Math.Clamp(y, short.MinValue, short.MaxValue)];
        var list = NativeMethods.XVaCreateNestedList(0, "spotLocation\0"u8, MemoryMarshal.AsBytes(spot), 0);
        if (list == 0)
        {
            return false;
        }

        _link.EnterInput();
        _ = NativeMethods.XSetICValues(_handle.Context, "preeditAttributes\0"u8, list, 0);
        _link.LeaveInput();
        _ = NativeMethods.XFree(list);
        return true;
    }

    /// <summary>Reads the text a key press commits, with more room when the first is too small.</summary>
    /// <param name="raw">The key press event.</param>
    /// <param name="buffer">The pooled buffer, which is exchanged for a larger one when needed.</param>
    /// <returns>The bytes of text, 0 when the press commits none.</returns>
    [ExcludeFromCodeCoverage(Justification = "Only an input method server commits more text than the first buffer holds, and no test machine runs one.")]
    private int LookUp(ReadOnlySpan<byte> raw, ref byte[] buffer)
    {
        var count = NativeMethods.Xutf8LookupString(_handle.Context, raw, buffer, buffer.Length, out _, out var status);
        if (status == BufferOverflow)
        {
            ArrayPool<byte>.Shared.Return(buffer);
            buffer = ArrayPool<byte>.Shared.Rent(count);
            count = NativeMethods.Xutf8LookupString(_handle.Context, raw, buffer, buffer.Length, out _, out status);
        }

        return status is LookupChars or LookupBoth ? count : 0;
    }

    /// <summary>Makes an input context whose preedit the window draws, from callbacks.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The context, or 0 when the method offers no callback style.</returns>
    private nint CreateCallbackContext(nint window)
    {
        var client = _handle.ClientData(_preedit);

        // Each pair is an XIMCallback. Stack memory does not move, so the list may point at it until the context has copied them.
        Span<nint> callbacks = stackalloc nint[CallbackCount * CallbackValues];
        ReadOnlySpan<nint> procedures =
        [
            X11PreeditCallbacks.StartAddress(),
            X11PreeditCallbacks.DoneAddress(),
            X11PreeditCallbacks.DrawAddress(),
            X11PreeditCallbacks.CaretAddress(),
        ];
        for (var i = 0; i < CallbackCount; i++)
        {
            callbacks[i * CallbackValues] = client;
            callbacks[(i * CallbackValues) + 1] = procedures[i];
        }

        var list = NativeMethods.XVaCreateNestedList(
            0,
            "preeditStartCallback\0"u8,
            callbacks[..CallbackValues],
            "preeditDoneCallback\0"u8,
            callbacks.Slice(CallbackValues, CallbackValues),
            "preeditDrawCallback\0"u8,
            callbacks.Slice(CallbackValues * CallbackValues, CallbackValues),
            "preeditCaretCallback\0"u8,
            callbacks[^CallbackValues..],
            0);
        return CreateContextWith(window, list);
    }

    /// <summary>Creates a context that describes its composition to the callbacks of a list, and frees the list.</summary>
    /// <param name="window">The window.</param>
    /// <param name="list">The callbacks, or 0 when Xlib made none.</param>
    /// <returns>The context, or 0 when the method cannot make one.</returns>
    [ExcludeFromCodeCoverage(Justification = "Xlib gives no list only when it is out of memory.")]
    private nint CreateContextWith(nint window, nint list)
    {
        if (list == 0)
        {
            return 0;
        }

        var context = NativeMethods.XCreateIC(
            _handle.Method,
            "inputStyle\0"u8,
            Callbacks,
            "clientWindow\0"u8,
            window,
            "focusWindow\0"u8,
            window,
            "preeditAttributes\0"u8,
            list,
            0);
        _ = NativeMethods.XFree(list);
        return context;
    }
}
