// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Platform.Windows.Win32;

/// <summary>Follows the input method through the IMM32 messages: publishes the text being built, types the text committed and places the candidate window.</summary>
/// <param name="events">Receives the committed text as typed text events.</param>
/// <param name="readString">Reads a composition string of the window: <c>GCS_COMPSTR</c> or <c>GCS_RESULTSTR</c>.</param>
/// <param name="readCursor">Reads the cursor place in the composition string, in characters.</param>
/// <remarks>
/// Source: the Input Method Manager of Windows: the <c>WM_IME_STARTCOMPOSITION</c>, <c>WM_IME_COMPOSITION</c>, <c>WM_IME_ENDCOMPOSITION</c> and
/// <c>WM_IME_SETCONTEXT</c> messages and <c>ImmGetCompositionString</c>. The default composition window is turned off, and the window shows the
/// composition itself from <see cref="Compositions"/>.
/// </remarks>
[DebuggerDisplay("Win32InputMethod")]
[SupportedOSPlatform("windows")]
public sealed class Win32InputMethod(IObserver<WindowEvent> events, Func<nint, uint, string?> readString, Func<nint, int> readCursor) : IDisposable
{
    /// <summary>The WM_IME_STARTCOMPOSITION message.</summary>
    public static readonly uint StartComposition = 0x010D;

    /// <summary>The WM_IME_ENDCOMPOSITION message.</summary>
    public static readonly uint EndComposition = 0x010E;

    /// <summary>The WM_IME_COMPOSITION message.</summary>
    public static readonly uint Composition = 0x010F;

    /// <summary>The WM_IME_SETCONTEXT message.</summary>
    public static readonly uint SetContext = 0x0281;

    /// <summary>The GCS_COMPSTR index: the text being built.</summary>
    public static readonly uint CompositionString = 0x0008;

    /// <summary>The <c>WM_IME_REQUEST</c> message, in which the input method asks for the text around the cursor.</summary>
    public static readonly uint Request = 0x0288;

    /// <summary>The request for text to convert again.</summary>
    public static readonly uint ReconvertRequest = 0x0004;

    /// <summary>The request to agree to the range the input method will convert again.</summary>
    public static readonly uint ConfirmReconvertRequest = 0x0005;

    /// <summary>The request for the text around the cursor, to predict from.</summary>
    public static readonly uint DocumentFeedRequest = 0x0007;

    /// <summary>The GCS_RESULTSTR index: the text committed.</summary>
    public static readonly uint ResultString = 0x0800;

    /// <summary>The most bytes of surrounding text given, as much as Wayland takes.</summary>
    private const int SurroundingBytes = 4000;

    /// <summary>The GCS_CURSORPOS index: the cursor in the text being built.</summary>
    private const uint CursorPosition = 0x0080;

    /// <summary>The bit of WM_IME_SETCONTEXT that shows the system's composition window.</summary>
    private const long ShowCompositionWindow = 0x80000000L;

    /// <summary>The CFS_POINT style of a composition window placed at a point.</summary>
    private const int PointStyle = 0x0002;

    /// <summary>The CFS_CANDIDATEPOS style of a candidate window placed at a point.</summary>
    private const int CandidateStyle = 0x0040;

    /// <summary>The number of ints in a CANDIDATEFORM.</summary>
    private const int CandidateInts = 8;

    /// <summary>The number of ints in a COMPOSITIONFORM.</summary>
    private const int CompositionInts = 7;

    /// <summary>The calls IMM32 answers.</summary>
    private static readonly Win32CompositionCalls Imm32 = new(NativeMethods.ImmGetContext, NativeMethods.ImmGetCompositionString, NativeMethods.ImmReleaseContext);

    /// <summary>Carries the text being built.</summary>
    private readonly Signal<TextComposition> _compositions = new();

    /// <summary>Whether a composition is showing.</summary>
    private bool _showing;

    /// <summary>The focused control, which holds the text around the cursor.</summary>
    private TextInputState _control;

    /// <summary>The part of the text last given to the input method, which the range it confirms is counted in.</summary>
    private SurroundingWindow? _given;

    /// <summary>Gets the text being built. A composition with empty text means it ended.</summary>
    public IObservable<TextComposition> Compositions => _compositions;

    /// <summary>Makes an input method that reads through IMM32.</summary>
    /// <param name="events">Receives the committed text.</param>
    /// <returns>The input method.</returns>
    [SupportedOSPlatform("windows")]
    public static Win32InputMethod ForWindows(IObserver<WindowEvent> events) => new(events, ReadString, ReadCursor);

    /// <summary>Places the input method's candidate window beside the text cursor.</summary>
    /// <param name="window">The window.</param>
    /// <param name="area">The cursor's rectangle in the client area.</param>
    [SupportedOSPlatform("windows")]
    public static void SetArea(nint window, in TextInputArea area)
    {
        var context = NativeMethods.ImmGetContext(window);
        if (context == 0)
        {
            return;
        }

        Span<int> composition = stackalloc int[CompositionInts];
        composition.Clear();
        composition[0] = PointStyle;
        composition[1] = area.X;
        composition[2] = area.Y;
        _ = NativeMethods.ImmSetCompositionWindow(context, composition);

        // dwIndex, dwStyle, ptCurrentPos, rcArea.
        Span<int> candidate = stackalloc int[CandidateInts];
        candidate.Clear();
        candidate[1] = CandidateStyle;
        candidate[2] = area.X;
        candidate[3] = area.Y + area.Height;
        _ = NativeMethods.ImmSetCandidateWindow(context, candidate);
        _ = NativeMethods.ImmReleaseContext(window, context);
    }

    /// <summary>Takes the focused control, or none, whose text the input method may ask for.</summary>
    /// <param name="control">The control; a default value for none.</param>
    public void Surround(in TextInputState control)
    {
        _control = control;
        _given = null;
    }

    /// <summary>
    /// Answers a <c>WM_IME_REQUEST</c> about the text around the cursor. A RECONVERTSTRING is written into the input method\x27s
    /// buffer, or its size given when there is none; a confirmed range is reported as
    /// <see cref="WindowEventKind.SurroundingSelected"/>.
    /// </summary>
    /// <param name="request">The request, the message\x27s first parameter.</param>
    /// <param name="data">The RECONVERTSTRING, the message\x27s second parameter; it must be from this thread\x27s input method.</param>
    /// <param name="result">The message\x27s result.</param>
    /// <returns><see langword="true"/> when the request was answered.</returns>
    public bool TryAnswer(nuint request, nint data, out nint result)
    {
        result = 0;
        if (_control.SurroundingText is not { } text)
        {
            return false;
        }

        if (request == ConfirmReconvertRequest)
        {
            result = Confirm(data);
            return result != 0;
        }

        if (request != ReconvertRequest && request != DocumentFeedRequest)
        {
            return false;
        }

        var part = SurroundingTexts.Around(text, _control.SurroundingCursor, _control.SurroundingAnchor, SurroundingBytes);
        result = Win32Reconversion.Write(data, part, request == ReconvertRequest);
        _given = result != 0 && data != 0 ? part : _given;
        return result != 0;
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => _compositions.Dispose();

    /// <summary>Handles a message of the input method.</summary>
    /// <param name="window">The window.</param>
    /// <param name="message">The message.</param>
    /// <param name="secondary">The second parameter of the message, which for WM_IME_COMPOSITION says which strings changed.</param>
    /// <param name="forward">Receives the second parameter to hand to the window's own procedure, when the message is not consumed.</param>
    /// <returns><see langword="true"/> when the message was consumed and the window's own procedure must not see it.</returns>
    public bool TryHandle(nint window, uint message, nint secondary, out nint forward)
    {
        forward = secondary;
        if (message == SetContext)
        {
            forward = (nint)(secondary & ~ShowCompositionWindow);
            return false;
        }

        if (message == StartComposition)
        {
            return true;
        }

        if (message == EndComposition)
        {
            End();
            return false;
        }

        if (message != Composition)
        {
            return false;
        }

        if ((secondary & (nint)ResultString) != 0)
        {
            End();
            TextCommits.Report(readString(window, ResultString), 0, events);
        }

        if ((secondary & (nint)CompositionString) != 0)
        {
            Show(window);
        }

        return true;
    }

    /// <summary>Reads the cursor place in the composition string.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The place in characters, or -1.</returns>
    [SupportedOSPlatform("windows")]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int ReadCursor(nint window) => ReadCursor(window, Imm32);

    /// <summary>Reads the cursor place through the given calls.</summary>
    /// <param name="window">The window.</param>
    /// <param name="calls">The input context calls.</param>
    /// <returns>The place in characters, or -1.</returns>
    internal static int ReadCursor(nint window, Win32CompositionCalls calls)
    {
        var context = calls.GetContext(window);
        if (context == 0)
        {
            return -1;
        }

        var cursor = calls.Read(context, CursorPosition, default, 0);
        _ = calls.Release(window, context);
        return cursor;
    }

    /// <summary>Reads a composition string of a window through the given calls.</summary>
    /// <param name="window">The window.</param>
    /// <param name="index">Which string.</param>
    /// <param name="calls">The input context calls.</param>
    /// <returns>The string, or <see langword="null"/>.</returns>
    internal static string? ReadString(nint window, uint index, Win32CompositionCalls calls)
    {
        var context = calls.GetContext(window);
        if (context == 0)
        {
            return null;
        }

        var bytes = calls.Read(context, index, default, 0);
        string? text = null;
        if (bytes > 0)
        {
            var buffer = ArrayPool<byte>.Shared.Rent(bytes);
            var written = calls.Read(context, index, buffer, (uint)bytes);

            // A failed read gives a negative count, which reads as no text.
            text = new(MemoryMarshal.Cast<byte, char>(buffer.AsSpan(0, Math.Max(0, written))));
            ArrayPool<byte>.Shared.Return(buffer);
        }

        _ = calls.Release(window, context);
        return text;
    }

    /// <summary>Reads a composition string of a window through IMM32.</summary>
    /// <param name="window">The window.</param>
    /// <param name="index">Which string.</param>
    /// <returns>The string, or <see langword="null"/>.</returns>
    [SupportedOSPlatform("windows")]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static string? ReadString(nint window, uint index) => ReadString(window, index, Imm32);

    /// <summary>Selects the range the input method is about to convert again, when it lies within what it was given.</summary>
    /// <param name="data">The RECONVERTSTRING naming the range.</param>
    /// <returns>1 when the range was taken, else 0.</returns>
    private nint Confirm(nint data)
    {
        if (_given is not { } given || !Win32Reconversion.TryReadRange(data, given.Text.Length, out var range))
        {
            return 0;
        }

        events.OnNext(new(WindowEventKind.SurroundingSelected, given.Start + range.Start, given.Start + range.Start + range.Length, 0, 0));
        return 1;
    }

    /// <summary>Publishes the text being built.</summary>
    /// <param name="window">The window.</param>
    private void Show(nint window)
    {
        var text = readString(window, CompositionString);
        if (string.IsNullOrEmpty(text))
        {
            End();
            return;
        }

        var cursor = Math.Clamp(readCursor(window), -1, text.Length);
        _showing = true;
        _compositions.OnNext(new(text, cursor, cursor));
    }

    /// <summary>Says the composition ended, when one was showing.</summary>
    private void End()
    {
        if (!_showing)
        {
            return;
        }

        _showing = false;
        _compositions.OnNext(new(string.Empty, -1, -1));
    }
}
