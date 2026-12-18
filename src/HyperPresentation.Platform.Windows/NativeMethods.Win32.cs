// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using HyperPresentation.Platform.Windows.Win32;

namespace HyperPresentation.Platform.Windows;

/// <summary>Source generated entry points of user32, gdi32 and kernel32 for the window platform layer.</summary>
[SupportedOSPlatform("windows")]
internal static partial class NativeMethods
{
    /// <summary>The handle Windows takes to mean the process that asks.</summary>
    internal const nint CurrentProcess = -1;

    /// <summary>The user32 library.</summary>
    private const string User32 = "user32.dll";

    /// <summary>The gdi32 library.</summary>
    private const string Gdi32 = "gdi32.dll";

    /// <summary>The kernel32 library.</summary>
    private const string Kernel32 = "kernel32.dll";

    /// <summary>The shell library.</summary>
    private const string Shell32 = "shell32.dll";

    /// <summary>The common dialogs library.</summary>
    private const string Comdlg32 = "comdlg32.dll";

    /// <summary>The input method manager library.</summary>
    private const string Imm32 = "imm32.dll";

    /// <summary>The OLE library.</summary>
    private const string Ole32 = "ole32.dll";

    /// <summary>Native <c>GetKeyState</c>.</summary>
    /// <param name="key">The virtual key code.</param>
    /// <returns>The key state, with the top bit set when the key is down.</returns>
    [LibraryImport(User32, EntryPoint = "GetKeyState")]
    internal static partial short GetKeyState(int key);

    /// <summary>Native <c>GetModuleHandleW</c>.</summary>
    /// <param name="name">The module name, or null for the executable.</param>
    /// <returns>The module handle.</returns>
    [LibraryImport(Kernel32, EntryPoint = "GetModuleHandleW", StringMarshalling = StringMarshalling.Utf16)]
    internal static partial nint GetModuleHandle(string? name);

    /// <summary>Native <c>RegisterClassExW</c>.</summary>
    /// <param name="windowClass">The WNDCLASSEXW.</param>
    /// <returns>The class atom, or 0 on failure.</returns>
    [LibraryImport(User32, EntryPoint = "RegisterClassExW")]
    internal static partial ushort RegisterClass(ReadOnlySpan<byte> windowClass);

    /// <summary>Native <c>CreateWindowExW</c>.</summary>
    /// <param name="exStyle">The extended style.</param>
    /// <param name="className">The class name.</param>
    /// <param name="title">The title.</param>
    /// <param name="style">The style.</param>
    /// <param name="x">The left edge.</param>
    /// <param name="y">The top edge.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="parent">The parent window.</param>
    /// <param name="menu">The menu.</param>
    /// <param name="instance">The module handle.</param>
    /// <param name="parameter">A value handed to the window procedure at creation.</param>
    /// <returns>The window handle, or 0 on failure.</returns>
    [LibraryImport(User32, EntryPoint = "CreateWindowExW", StringMarshalling = StringMarshalling.Utf16)]
    internal static partial nint CreateWindow(uint exStyle, string className, string title, uint style, int x, int y, int width, int height, nint parent, nint menu, nint instance, nint parameter);

    /// <summary>Native <c>ChooseColorW</c>: the system's colour chooser, modal to its owner.</summary>
    /// <param name="choice">The chooser's settings, which take the colour chosen.</param>
    /// <returns>Nonzero when the user chose a colour.</returns>
    [LibraryImport(Comdlg32, EntryPoint = "ChooseColorW")]
    internal static partial int ChooseColor(ref ColorChoice choice);

    /// <summary>Native <c>MessageBoxW</c>: the system's message box, modal to its owner.</summary>
    /// <param name="owner">The owner window.</param>
    /// <param name="text">The message.</param>
    /// <param name="caption">The heading, shown as the box's title.</param>
    /// <param name="type">The buttons and icon.</param>
    /// <returns>The button chosen.</returns>
    [LibraryImport(User32, EntryPoint = "MessageBoxW", StringMarshalling = StringMarshalling.Utf16)]
    internal static partial int MessageBox(nint owner, string text, string caption, uint type);

    /// <summary>Native <c>DestroyWindow</c>.</summary>
    /// <param name="window">The window.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport(User32, EntryPoint = "DestroyWindow")]
    internal static partial int DestroyWindow(nint window);

    /// <summary>Native <c>ShowWindow</c>.</summary>
    /// <param name="window">The window.</param>
    /// <param name="command">The show command.</param>
    /// <returns>Nonzero when it was shown before.</returns>
    [LibraryImport(User32, EntryPoint = "ShowWindow")]
    internal static partial int ShowWindow(nint window, int command);

    /// <summary>Native <c>SetWindowTextW</c>.</summary>
    /// <param name="window">The window.</param>
    /// <param name="title">The title.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport(User32, EntryPoint = "SetWindowTextW", StringMarshalling = StringMarshalling.Utf16)]
    internal static partial int SetWindowText(nint window, string title);

    /// <summary>Native <c>DefWindowProcW</c>.</summary>
    /// <param name="window">The window.</param>
    /// <param name="message">The message.</param>
    /// <param name="primary">The first parameter.</param>
    /// <param name="secondary">The second parameter.</param>
    /// <returns>The result.</returns>
    [LibraryImport(User32, EntryPoint = "DefWindowProcW")]
    internal static partial nint DefWindowProc(nint window, uint message, nuint primary, nint secondary);

    /// <summary>Native <c>PeekMessageW</c>.</summary>
    /// <param name="message">Receives the MSG.</param>
    /// <param name="window">The window, or 0 for any of the thread.</param>
    /// <param name="min">The first message.</param>
    /// <param name="max">The last message.</param>
    /// <param name="remove">1 to remove the message.</param>
    /// <returns>Nonzero when a message was available.</returns>
    [LibraryImport(User32, EntryPoint = "PeekMessageW")]
    internal static partial int PeekMessage(Span<byte> message, nint window, uint min, uint max, uint remove);

    /// <summary>Native <c>MsgWaitForMultipleObjectsEx</c> with no handles, to wait for a message.</summary>
    /// <param name="count">The handle count, 0.</param>
    /// <param name="handles">The handles, 0 for none.</param>
    /// <param name="milliseconds">The longest wait.</param>
    /// <param name="wakeMask">The message kinds that wake the wait.</param>
    /// <param name="flags">The flags.</param>
    /// <returns>The wait result.</returns>
    [LibraryImport(User32, EntryPoint = "MsgWaitForMultipleObjectsEx")]
    internal static partial uint WaitForMessage(uint count, nint handles, uint milliseconds, uint wakeMask, uint flags);

    /// <summary>Native <c>PostThreadMessageW</c>.</summary>
    /// <param name="thread">The thread's id.</param>
    /// <param name="message">The message.</param>
    /// <param name="primary">The first parameter.</param>
    /// <param name="secondary">The second parameter.</param>
    /// <returns>Nonzero when posted.</returns>
    [LibraryImport(User32, EntryPoint = "PostThreadMessageW")]
    internal static partial int PostThreadMessage(uint thread, uint message, nuint primary, nint secondary);

    /// <summary>Native <c>PostQuitMessage</c>.</summary>
    /// <param name="exitCode">The exit code the quit message carries.</param>
    [LibraryImport(User32, EntryPoint = "PostQuitMessage")]
    internal static partial void PostQuitMessage(int exitCode);

    /// <summary>Native <c>GetCurrentThreadId</c>.</summary>
    /// <returns>The calling thread's id.</returns>
    [LibraryImport("kernel32.dll", EntryPoint = "GetCurrentThreadId")]
    internal static partial uint GetCurrentThreadId();

    /// <summary>Native <c>TranslateMessage</c>.</summary>
    /// <param name="message">The MSG.</param>
    /// <returns>Nonzero when translated.</returns>
    [LibraryImport(User32, EntryPoint = "TranslateMessage")]
    internal static partial int TranslateMessage(ReadOnlySpan<byte> message);

    /// <summary>Native <c>DispatchMessageW</c>.</summary>
    /// <param name="message">The MSG.</param>
    /// <returns>The window procedure result.</returns>
    [LibraryImport(User32, EntryPoint = "DispatchMessageW")]
    internal static partial nint DispatchMessage(ReadOnlySpan<byte> message);

    /// <summary>Native <c>SetWindowLongPtrW</c>.</summary>
    /// <param name="window">The window.</param>
    /// <param name="index">The slot, -21 for user data.</param>
    /// <param name="value">The value.</param>
    /// <returns>The old value.</returns>
    [LibraryImport(User32, EntryPoint = "SetWindowLongPtrW")]
    internal static partial nint SetWindowLongPtr(nint window, int index, nint value);

    /// <summary>Native <c>GetWindowLongPtrW</c>.</summary>
    /// <param name="window">The window.</param>
    /// <param name="index">The slot.</param>
    /// <returns>The value.</returns>
    [LibraryImport(User32, EntryPoint = "GetWindowLongPtrW")]
    internal static partial nint GetWindowLongPtr(nint window, int index);

    /// <summary>Native <c>LoadCursorW</c>.</summary>
    /// <param name="instance">The module, 0 for system cursors.</param>
    /// <param name="cursor">The system cursor id.</param>
    /// <returns>The cursor.</returns>
    [LibraryImport(User32, EntryPoint = "LoadCursorW")]
    internal static partial nint LoadCursor(nint instance, nint cursor);

    /// <summary>Native <c>SetCursor</c>.</summary>
    /// <param name="cursor">The cursor.</param>
    /// <returns>The previous cursor.</returns>
    [LibraryImport(User32, EntryPoint = "SetCursor")]
    internal static partial nint SetCursor(nint cursor);

    /// <summary>Native <c>ClientToScreen</c>.</summary>
    /// <param name="window">The window.</param>
    /// <param name="point">A POINT in client pixels on entry and in screen pixels on return.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport(User32, EntryPoint = "ClientToScreen")]
    internal static partial int ClientToScreen(nint window, Span<int> point);

    /// <summary>Requests a client-area pointer leave notification.</summary>
    /// <param name="request">The tracking request.</param>
    /// <returns>Nonzero when tracking started.</returns>
    [LibraryImport(User32)]
    internal static partial int TrackMouseEvent(ref TrackMouseRequest request);

    /// <summary>Native <c>GetClientRect</c>.</summary>
    /// <param name="window">The window.</param>
    /// <param name="rect">Receives left, top, right, bottom as four ints.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport(User32, EntryPoint = "GetClientRect")]
    internal static partial int GetClientRect(nint window, Span<int> rect);

    /// <summary>Native <c>GetDC</c>.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The device context.</returns>
    [LibraryImport(User32, EntryPoint = "GetDC")]
    internal static partial nint GetDeviceContext(nint window);

    /// <summary>Native <c>ReleaseDC</c>.</summary>
    /// <param name="window">The window.</param>
    /// <param name="deviceContext">The device context.</param>
    /// <returns>1 when released.</returns>
    [LibraryImport(User32, EntryPoint = "ReleaseDC")]
    internal static partial int ReleaseDeviceContext(nint window, nint deviceContext);

    /// <summary>Native <c>InvalidateRect</c>, which may be called from any thread.</summary>
    /// <param name="window">The window.</param>
    /// <param name="rect">The address of the area, or 0 for all.</param>
    /// <param name="erase">Nonzero to erase the background first.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport(User32, EntryPoint = "InvalidateRect")]
    internal static partial int InvalidateRect(nint window, nint rect, int erase);

    /// <summary>Native <c>PostMessageW</c>, which may be called from any thread.</summary>
    /// <param name="window">The window.</param>
    /// <param name="message">The message number.</param>
    /// <param name="primary">The first parameter.</param>
    /// <param name="secondary">The second parameter.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport(User32, EntryPoint = "PostMessageW")]
    internal static partial int PostMessage(nint window, uint message, nuint primary, nint secondary);

    /// <summary>Native <c>SetDIBitsToDevice</c>.</summary>
    /// <param name="deviceContext">The device context.</param>
    /// <param name="x">The destination left edge.</param>
    /// <param name="y">The destination top edge.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="sourceX">The source left edge.</param>
    /// <param name="sourceY">The source top edge.</param>
    /// <param name="startScan">The first scan line.</param>
    /// <param name="scanLines">The number of scan lines.</param>
    /// <param name="bits">The pixels.</param>
    /// <param name="info">The BITMAPINFO.</param>
    /// <param name="usage">0 for RGB colours.</param>
    /// <returns>The scan lines copied.</returns>
    [LibraryImport(Gdi32, EntryPoint = "SetDIBitsToDevice")]
    internal static partial int SetDIBitsToDevice(
        nint deviceContext,
        int x,
        int y,
        uint width,
        uint height,
        int sourceX,
        int sourceY,
        uint startScan,
        uint scanLines,
        ReadOnlySpan<byte> bits,
        ReadOnlySpan<byte> info,
        uint usage);

    /// <summary>Native <c>SetProcessDpiAwarenessContext</c>.</summary>
    /// <param name="context">The awareness context.</param>
    /// <returns>Nonzero on success, 0 when the process already has a setting.</returns>
    [LibraryImport(User32, EntryPoint = "SetProcessDpiAwarenessContext")]
    internal static partial int SetProcessDpiAwarenessContext(nint context);

    /// <summary>Native <c>DragAcceptFiles</c>.</summary>
    /// <param name="window">The window.</param>
    /// <param name="accept">Nonzero to accept files dropped on the window.</param>
    [LibraryImport(Shell32, EntryPoint = "DragAcceptFiles")]
    internal static partial void DragAcceptFiles(nint window, int accept);

    /// <summary>Native <c>DragQueryFileW</c>.</summary>
    /// <param name="drop">The drop handle from the message.</param>
    /// <param name="index">The file, or 0xFFFFFFFF to count them.</param>
    /// <param name="name">Receives the path as UTF-16.</param>
    /// <param name="size">The room in <paramref name="name"/>, in characters.</param>
    /// <returns>The characters copied.</returns>
    [LibraryImport(Shell32, EntryPoint = "DragQueryFileW")]
    internal static partial uint DragQueryFile(nint drop, uint index, Span<ushort> name, uint size);

    /// <summary>Native <c>DragQueryFileW</c> with no buffer, which asks for a count or a path's length.</summary>
    /// <param name="drop">The drop handle from the message.</param>
    /// <param name="index">The file, or 0xFFFFFFFF to count them.</param>
    /// <param name="name">The buffer's address, 0 for none.</param>
    /// <param name="size">The room in the buffer, 0 for none.</param>
    /// <returns>The number of files, or the length of a path.</returns>
    [LibraryImport(Shell32, EntryPoint = "DragQueryFileW")]
    internal static partial uint DragQueryFileLength(nint drop, uint index, nint name, uint size);

    /// <summary>Native <c>DragQueryPoint</c>.</summary>
    /// <param name="drop">The drop handle from the message.</param>
    /// <param name="point">Receives a POINT, the place of the drop in client pixels.</param>
    /// <returns>Nonzero when the drop is in the client area.</returns>
    [LibraryImport(Shell32, EntryPoint = "DragQueryPoint")]
    internal static partial int DragQueryPoint(nint drop, Span<int> point);

    /// <summary>Native <c>DragFinish</c>.</summary>
    /// <param name="drop">The drop handle from the message.</param>
    [LibraryImport(Shell32, EntryPoint = "DragFinish")]
    internal static partial void DragFinish(nint drop);

    /// <summary>Native <c>SetForegroundWindow</c>.</summary>
    /// <param name="window">The window.</param>
    /// <returns>Nonzero when the window was brought to the front.</returns>
    [LibraryImport(User32, EntryPoint = "SetForegroundWindow")]
    internal static partial int SetForegroundWindow(nint window);

    /// <summary>Native <c>IsIconic</c>.</summary>
    /// <param name="window">The window.</param>
    /// <returns>Nonzero when the window is minimised.</returns>
    [LibraryImport(User32, EntryPoint = "IsIconic")]
    internal static partial int IsIconic(nint window);

    /// <summary>Native <c>InSendMessage</c>.</summary>
    /// <returns>Nonzero while handling a message sent from another thread or process.</returns>
    [LibraryImport(User32, EntryPoint = "InSendMessage")]
    internal static partial int InSendMessage();

    /// <summary>Native <c>IsZoomed</c>.</summary>
    /// <param name="window">The window.</param>
    /// <returns>Nonzero when the window is maximised.</returns>
    [LibraryImport(User32, EntryPoint = "IsZoomed")]
    internal static partial int IsZoomed(nint window);

    /// <summary>Native <c>GetWindowRect</c>.</summary>
    /// <param name="window">The window.</param>
    /// <param name="rect">Receives left, top, right and bottom, as four ints.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport(User32, EntryPoint = "GetWindowRect")]
    internal static partial int GetWindowRect(nint window, Span<int> rect);

    /// <summary>Native <c>MonitorFromWindow</c>.</summary>
    /// <param name="window">The window.</param>
    /// <param name="flags">What to do when the window is on no monitor.</param>
    /// <returns>The monitor the window is mostly on.</returns>
    [LibraryImport(User32, EntryPoint = "MonitorFromWindow")]
    internal static partial nint MonitorFromWindow(nint window, uint flags);

    /// <summary>Native <c>GetMonitorInfoW</c>.</summary>
    /// <param name="monitor">The monitor.</param>
    /// <param name="info">A <c>MONITORINFO</c> whose size is filled in, and which receives the screen's rectangle.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport(User32, EntryPoint = "GetMonitorInfoW")]
    internal static partial int GetMonitorInfo(nint monitor, Span<byte> info);

    /// <summary>Native <c>GetDpiForWindow</c>.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The dots per inch of the display the window is on, or 0 on failure.</returns>
    [LibraryImport(User32, EntryPoint = "GetDpiForWindow")]
    internal static partial uint GetDpiForWindow(nint window);

    /// <summary>Native <c>SetWindowPos</c>.</summary>
    /// <param name="window">The window.</param>
    /// <param name="insertAfter">The window to place it behind, ignored with SWP_NOZORDER.</param>
    /// <param name="x">The left edge on the screen.</param>
    /// <param name="y">The top edge on the screen.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="flags">The sizing and positioning flags.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport(User32, EntryPoint = "SetWindowPos")]
    internal static partial int SetWindowPos(nint window, nint insertAfter, int x, int y, int width, int height, uint flags);

    /// <summary>Native <c>OpenClipboard</c>.</summary>
    /// <param name="window">The window that owns the clipboard while it is open.</param>
    /// <returns>Nonzero on success, 0 when another application holds the clipboard.</returns>
    [LibraryImport(User32, EntryPoint = "OpenClipboard")]
    internal static partial int OpenClipboard(nint window);

    /// <summary>Native <c>EmptyClipboard</c>.</summary>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport(User32, EntryPoint = "EmptyClipboard")]
    internal static partial int EmptyClipboard();

    /// <summary>Native <c>SetClipboardData</c>.</summary>
    /// <param name="format">The clipboard format.</param>
    /// <param name="memory">The movable global memory holding the data, which the system owns after a successful call.</param>
    /// <returns>The data handle, or 0 on failure.</returns>
    [LibraryImport(User32, EntryPoint = "SetClipboardData")]
    internal static partial nint SetClipboardData(uint format, nint memory);

    /// <summary>Native <c>GetClipboardData</c>.</summary>
    /// <param name="format">The clipboard format.</param>
    /// <returns>The memory handle of the data, owned by the clipboard, or 0 when it has none in that format.</returns>
    [LibraryImport(User32, EntryPoint = "GetClipboardData")]
    internal static partial nint GetClipboardData(uint format);

    /// <summary>Native <c>CloseClipboard</c>.</summary>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport(User32, EntryPoint = "CloseClipboard")]
    internal static partial int CloseClipboard();

    /// <summary>Native <c>ReadProcessMemory</c>, which fails on an address that cannot be read instead of faulting.</summary>
    /// <param name="process">The process.</param>
    /// <param name="address">The address to read from.</param>
    /// <param name="buffer">Receives the bytes.</param>
    /// <param name="size">The bytes wanted.</param>
    /// <param name="read">Receives the bytes read.</param>
    /// <returns>Nonzero when every byte was read.</returns>
    [LibraryImport(Kernel32, EntryPoint = "ReadProcessMemory")]
    internal static partial int ReadProcessMemory(nint process, nint address, Span<byte> buffer, nuint size, out nuint read);

    /// <summary>Native <c>GlobalAlloc</c>.</summary>
    /// <param name="flags">How the memory is allocated.</param>
    /// <param name="bytes">The bytes wanted.</param>
    /// <returns>The memory handle, or 0 on failure.</returns>
    [LibraryImport(Kernel32, EntryPoint = "GlobalAlloc")]
    internal static partial nint GlobalAlloc(uint flags, nuint bytes);

    /// <summary>Native <c>GlobalLock</c>.</summary>
    /// <param name="memory">The memory handle.</param>
    /// <returns>The address of the memory, or 0 on failure.</returns>
    [LibraryImport(Kernel32, EntryPoint = "GlobalLock")]
    internal static partial nint GlobalLock(nint memory);

    /// <summary>Native <c>GlobalUnlock</c>.</summary>
    /// <param name="memory">The memory handle.</param>
    /// <returns>Nonzero while the memory is still locked.</returns>
    [LibraryImport(Kernel32, EntryPoint = "GlobalUnlock")]
    internal static partial int GlobalUnlock(nint memory);

    /// <summary>Native <c>GlobalSize</c>.</summary>
    /// <param name="memory">The memory handle.</param>
    /// <returns>The size in bytes, or 0 on failure.</returns>
    [LibraryImport(Kernel32, EntryPoint = "GlobalSize")]
    internal static partial nuint GlobalSize(nint memory);

    /// <summary>Native <c>RegisterClipboardFormatW</c>.</summary>
    /// <param name="name">The format name.</param>
    /// <returns>The format number, or 0 on failure.</returns>
    [LibraryImport(User32, EntryPoint = "RegisterClipboardFormatW", StringMarshalling = StringMarshalling.Utf16)]
    internal static partial uint RegisterClipboardFormat(string name);

    /// <summary>Native <c>ImmGetContext</c>.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The input context, or 0.</returns>
    [LibraryImport(Imm32, EntryPoint = "ImmGetContext")]
    internal static partial nint ImmGetContext(nint window);

    /// <summary>Native <c>ImmReleaseContext</c>.</summary>
    /// <param name="window">The window.</param>
    /// <param name="context">The input context.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport(Imm32, EntryPoint = "ImmReleaseContext")]
    internal static partial int ImmReleaseContext(nint window, nint context);

    /// <summary>Native <c>ImmGetCompositionStringW</c>.</summary>
    /// <param name="context">The input context.</param>
    /// <param name="index">Which string or value.</param>
    /// <param name="buffer">Receives the text, empty to ask for the size.</param>
    /// <param name="bytes">The room in bytes.</param>
    /// <returns>The bytes written or needed, or a negative error.</returns>
    [LibraryImport(Imm32, EntryPoint = "ImmGetCompositionStringW")]
    internal static partial int ImmGetCompositionString(nint context, uint index, Span<byte> buffer, uint bytes);

    /// <summary>Native <c>ImmSetCompositionWindow</c>.</summary>
    /// <param name="context">The input context.</param>
    /// <param name="form">A COMPOSITIONFORM.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport(Imm32, EntryPoint = "ImmSetCompositionWindow")]
    internal static partial int ImmSetCompositionWindow(nint context, ReadOnlySpan<int> form);

    /// <summary>Native <c>ImmSetCandidateWindow</c>.</summary>
    /// <param name="context">The input context.</param>
    /// <param name="form">A CANDIDATEFORM.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport(Imm32, EntryPoint = "ImmSetCandidateWindow")]
    internal static partial int ImmSetCandidateWindow(nint context, ReadOnlySpan<int> form);

    /// <summary>Native <c>OleInitialize</c>.</summary>
    /// <param name="reserved">Zero.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(Ole32, EntryPoint = "OleInitialize")]
    internal static partial int OleInitialize(nint reserved);

    /// <summary>Native <c>OleUninitialize</c>.</summary>
    [LibraryImport(Ole32, EntryPoint = "OleUninitialize")]
    internal static partial void OleUninitialize();

    /// <summary>Native <c>DoDragDrop</c>.</summary>
    /// <param name="data">The IDataObject.</param>
    /// <param name="source">The IDropSource.</param>
    /// <param name="allowed">The effects allowed.</param>
    /// <param name="effect">Receives the effect.</param>
    /// <returns>DRAGDROP_S_DROP, DRAGDROP_S_CANCEL or an error.</returns>
    [LibraryImport(Ole32, EntryPoint = "DoDragDrop")]
    internal static partial int DoDragDrop(nint data, nint source, uint allowed, out uint effect);

    /// <summary>Native <c>SHCreateStdEnumFmtEtc</c>.</summary>
    /// <param name="count">The number of formats.</param>
    /// <param name="formats">The FORMATETC array.</param>
    /// <param name="enumerator">Receives the IEnumFORMATETC.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(Shell32, EntryPoint = "SHCreateStdEnumFmtEtc")]
    internal static partial int SHCreateStdEnumFmtEtc(uint count, ReadOnlySpan<byte> formats, out nint enumerator);

    /// <summary>Native <c>GlobalFree</c>.</summary>
    /// <param name="memory">The memory handle.</param>
    /// <returns>0 on success.</returns>
    [LibraryImport(Kernel32, EntryPoint = "GlobalFree")]
    internal static partial nint GlobalFree(nint memory);

    /// <summary>Native <c>GetSystemMetrics</c>.</summary>
    /// <param name="metric">The metric's index.</param>
    /// <returns>The value, or 0 for an index Windows does not know.</returns>
    [LibraryImport(User32, EntryPoint = "GetSystemMetrics")]
    internal static partial int GetSystemMetrics(int metric);

    /// <summary>Native <c>LoadImageW</c> for a resource named by its number.</summary>
    /// <param name="module">The module that holds the resource, or 0 to load a file or a system image.</param>
    /// <param name="name">The resource's number.</param>
    /// <param name="type">The kind of image.</param>
    /// <param name="width">The width asked for.</param>
    /// <param name="height">The height asked for.</param>
    /// <param name="flags">The load flags.</param>
    /// <returns>The image, or 0 on failure.</returns>
    [LibraryImport(User32, EntryPoint = "LoadImageW")]
    internal static partial nint LoadImage(nint module, nint name, uint type, int width, int height, uint flags);
}
