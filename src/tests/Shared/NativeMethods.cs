// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;

[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]

namespace HyperPresentation.Windowing.Tests;

/// <summary>Entry points of the UI Automation core library that the test client uses.</summary>
[SupportedOSPlatform("windows")]
internal static unsafe partial class NativeMethods
{
    /// <summary>The UI Automation core library.</summary>
    private const string UiaCore = "uiautomationcore";

    /// <summary>The user interface library.</summary>
    private const string User32 = "user32";

    /// <summary>The kernel library.</summary>
    private const string Kernel32 = "kernel32";

    /// <summary>The OLE automation library.</summary>
    private const string OleAut32 = "oleaut32";

    /// <summary>The graphics device interface library.</summary>
    private const string Gdi32 = "gdi32";

    /// <summary>The input method library.</summary>
    private const string Imm32 = "imm32";

    /// <summary>Native <c>GetClassLongPtrW</c>.</summary>
    /// <param name="window">The window.</param>
    /// <param name="index">The class value's index.</param>
    /// <returns>The value, or 0.</returns>
    [LibraryImport(User32, EntryPoint = "GetClassLongPtrW")]
    internal static partial nint GetClassLongPtr(nint window, int index);

    /// <summary>Native <c>LoadImageW</c> for a resource named by its number.</summary>
    /// <param name="module">The module that holds the resource.</param>
    /// <param name="name">The resource's number.</param>
    /// <param name="type">The kind of image.</param>
    /// <param name="width">The width asked for.</param>
    /// <param name="height">The height asked for.</param>
    /// <param name="flags">The load flags.</param>
    /// <returns>The image, or 0 on failure.</returns>
    [LibraryImport(User32, EntryPoint = "LoadImageW")]
    internal static partial nint LoadImage(nint module, nint name, uint type, int width, int height, uint flags);

    /// <summary>Native <c>GetPixel</c>.</summary>
    /// <param name="deviceContext">The device context.</param>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns>The colour as 0x00BBGGRR, or 0xFFFFFFFF when the point is not drawn on.</returns>
    [LibraryImport(Gdi32, EntryPoint = "GetPixel")]
    internal static partial uint GetPixel(nint deviceContext, int x, int y);

    /// <summary>Native <c>SafeArrayGetUBound</c>.</summary>
    /// <param name="array">The array.</param>
    /// <param name="dimension">The dimension, counted from one.</param>
    /// <param name="bound">Receives the upper bound.</param>
    /// <returns>An HRESULT.</returns>
    [LibraryImport(OleAut32, EntryPoint = "SafeArrayGetUBound")]
    internal static partial int SafeArrayGetUBound(nint array, uint dimension, out int bound);

    /// <summary>Native <c>SafeArrayAccessData</c>.</summary>
    /// <param name="array">The array.</param>
    /// <param name="data">Receives a pointer to the elements.</param>
    /// <returns>An HRESULT.</returns>
    [LibraryImport(OleAut32, EntryPoint = "SafeArrayAccessData")]
    internal static partial int SafeArrayAccessData(nint array, out nint data);

    /// <summary>Native <c>SafeArrayUnaccessData</c>.</summary>
    /// <param name="array">The array.</param>
    /// <returns>An HRESULT.</returns>
    [LibraryImport(OleAut32, EntryPoint = "SafeArrayUnaccessData")]
    internal static partial int SafeArrayUnaccessData(nint array);

    /// <summary>Native <c>SafeArrayDestroy</c>.</summary>
    /// <param name="array">The array.</param>
    /// <returns>An HRESULT.</returns>
    [LibraryImport(OleAut32, EntryPoint = "SafeArrayDestroy")]
    internal static partial int SafeArrayDestroy(nint array);

    /// <summary>Native <c>UiaNodeFromHandle</c>.</summary>
    /// <param name="window">The window.</param>
    /// <param name="node">Receives the node.</param>
    /// <returns>An HRESULT.</returns>
    [LibraryImport(UiaCore, EntryPoint = "UiaNodeFromHandle")]
    internal static partial int NodeFromHandle(nint window, out nint node);

    /// <summary>Native <c>UiaAddEvent</c>, which makes the process a listener for an event of a node.</summary>
    /// <param name="node">The node.</param>
    /// <param name="eventId">The event.</param>
    /// <param name="callback">Called when the event is raised.</param>
    /// <param name="scope">The tree scope to listen over.</param>
    /// <param name="properties">The properties to listen for, for a property change event.</param>
    /// <param name="propertyCount">The number of properties.</param>
    /// <param name="request">The UiaCacheRequest describing the data to hand the callback.</param>
    /// <param name="handle">Receives the handle of the registration.</param>
    /// <returns>An HRESULT.</returns>
    [LibraryImport(UiaCore, EntryPoint = "UiaAddEvent")]
    internal static partial int AddEvent(nint node, int eventId, delegate* unmanaged<nint, nint, nint, void> callback, int scope, int* properties, int propertyCount, byte* request, out nint handle);

    /// <summary>Native <c>UiaRemoveEvent</c>.</summary>
    /// <param name="handle">The handle of the registration.</param>
    /// <returns>An HRESULT.</returns>
    [LibraryImport(UiaCore, EntryPoint = "UiaRemoveEvent")]
    internal static partial int RemoveEvent(nint handle);

    /// <summary>Native <c>UiaGetPropertyValue</c>.</summary>
    /// <param name="node">The node.</param>
    /// <param name="propertyId">The property id.</param>
    /// <param name="value">Receives the VARIANT.</param>
    /// <returns>An HRESULT.</returns>
    [LibraryImport(UiaCore, EntryPoint = "UiaGetPropertyValue")]
    internal static partial int GetPropertyValue(nint node, int propertyId, byte* value);

    /// <summary>Native <c>UiaNodeRelease</c>.</summary>
    /// <param name="node">The node.</param>
    /// <returns>Nonzero when released.</returns>
    [LibraryImport(UiaCore, EntryPoint = "UiaNodeRelease")]
    internal static partial int NodeRelease(nint node);

    /// <summary>Native <c>PostMessageW</c>.</summary>
    /// <param name="window">The window.</param>
    /// <param name="message">The message number.</param>
    /// <param name="primary">The first parameter.</param>
    /// <param name="secondary">The second parameter.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport(User32, EntryPoint = "PostMessageW")]
    internal static partial int PostMessage(nint window, uint message, nuint primary, nint secondary);

    /// <summary>Native <c>FindWindowW</c>.</summary>
    /// <param name="className">The window's class.</param>
    /// <param name="title">The window's title.</param>
    /// <returns>The window, or zero when there is none.</returns>
    [LibraryImport(User32, EntryPoint = "FindWindowW", StringMarshalling = StringMarshalling.Utf16)]
    internal static partial nint FindWindow(string className, string title);

    /// <summary>Native <c>GetKeyboardState</c>, which copies the calling thread's table of 256 key states.</summary>
    /// <param name="states">Receives the 256 bytes.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport(User32, EntryPoint = "GetKeyboardState")]
    internal static partial int GetKeyboardState(byte* states);

    /// <summary>Native <c>SetKeyboardState</c>, which replaces the calling thread's table of 256 key states.</summary>
    /// <param name="states">The 256 bytes.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport(User32, EntryPoint = "SetKeyboardState")]
    internal static partial int SetKeyboardState(byte* states);

    /// <summary>Native <c>GetDlgItem</c>.</summary>
    /// <param name="dialog">The dialog.</param>
    /// <param name="id">The control's id.</param>
    /// <returns>The control, or 0.</returns>
    [LibraryImport(User32, EntryPoint = "GetDlgItem")]
    internal static partial nint GetDialogItem(nint dialog, int id);

    /// <summary>Native <c>SendMessageW</c>, which runs the window's procedure and waits for its answer.</summary>
    /// <param name="window">The window.</param>
    /// <param name="message">The message number.</param>
    /// <param name="primary">The first parameter.</param>
    /// <param name="secondary">The second parameter.</param>
    /// <returns>The window's answer.</returns>
    [LibraryImport(User32, EntryPoint = "SendMessageW")]
    internal static partial nint SendMessage(nint window, uint message, nuint primary, nint secondary);

    /// <summary>Native <c>SendMessageW</c> with the text of a window as the second parameter.</summary>
    /// <param name="window">The window.</param>
    /// <param name="message">The message number.</param>
    /// <param name="primary">The first parameter.</param>
    /// <param name="text">The text.</param>
    /// <returns>The window's answer.</returns>
    [LibraryImport(User32, EntryPoint = "SendMessageW", StringMarshalling = StringMarshalling.Utf16)]
    internal static partial nint SendMessageText(nint window, uint message, nuint primary, string text);

    /// <summary>Native <c>PostThreadMessageW</c>.</summary>
    /// <param name="thread">The thread.</param>
    /// <param name="message">The message number.</param>
    /// <param name="primary">The first parameter.</param>
    /// <param name="secondary">The second parameter.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport(User32, EntryPoint = "PostThreadMessageW")]
    internal static partial int PostThreadMessage(uint thread, uint message, nuint primary, nint secondary);

    /// <summary>Native <c>GetCurrentThreadId</c>.</summary>
    /// <returns>The thread's id.</returns>
    [LibraryImport(Kernel32, EntryPoint = "GetCurrentThreadId")]
    internal static partial uint GetCurrentThreadId();

    /// <summary>Native <c>GetWindow</c>.</summary>
    /// <param name="window">The window.</param>
    /// <param name="command">Which related window to get.</param>
    /// <returns>The related window, or 0.</returns>
    [LibraryImport(User32, EntryPoint = "GetWindow")]
    internal static partial nint GetWindow(nint window, uint command);

    /// <summary>Native <c>EnumChildWindows</c>.</summary>
    /// <param name="parent">The parent window.</param>
    /// <param name="callback">Called with each descendant and the reference value; return nonzero to go on.</param>
    /// <param name="reference">The reference value.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport(User32, EntryPoint = "EnumChildWindows")]
    internal static partial int EnumChildWindows(nint parent, delegate* unmanaged<nint, nint, int> callback, nint reference);

    /// <summary>Native <c>GetClassNameW</c>.</summary>
    /// <param name="window">The window.</param>
    /// <param name="name">Receives the class name.</param>
    /// <param name="capacity">The size of the buffer in characters.</param>
    /// <returns>The length of the class name.</returns>
    [LibraryImport(User32, EntryPoint = "GetClassNameW")]
    internal static partial int GetClassName(nint window, char* name, int capacity);

    /// <summary>Native <c>OpenClipboard</c>.</summary>
    /// <param name="window">The window that opens the clipboard.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport(User32, EntryPoint = "OpenClipboard")]
    internal static partial int OpenClipboard(nint window);

    /// <summary>Native <c>GetClipboardData</c>.</summary>
    /// <param name="format">The clipboard format.</param>
    /// <returns>The memory handle of the data, or 0 when the clipboard has none in that format.</returns>
    [LibraryImport(User32, EntryPoint = "GetClipboardData")]
    internal static partial nint GetClipboardData(uint format);

    /// <summary>Native <c>CloseClipboard</c>.</summary>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport(User32, EntryPoint = "CloseClipboard")]
    internal static partial int CloseClipboard();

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

    /// <summary>Native <c>ImmGetContext</c>.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The window's input context, or 0.</returns>
    [LibraryImport(Imm32, EntryPoint = "ImmGetContext")]
    internal static partial nint ImmGetContext(nint window);

    /// <summary>Native <c>ImmReleaseContext</c>.</summary>
    /// <param name="window">The window.</param>
    /// <param name="context">The context.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport(Imm32, EntryPoint = "ImmReleaseContext")]
    internal static partial int ImmReleaseContext(nint window, nint context);

    /// <summary>Native <c>ImmSetCompositionStringW</c>.</summary>
    /// <param name="context">The context.</param>
    /// <param name="index">What to set.</param>
    /// <param name="text">The composition text.</param>
    /// <param name="bytes">Its length in bytes.</param>
    /// <param name="reading">The reading text.</param>
    /// <param name="readingBytes">Its length.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport(Imm32, EntryPoint = "ImmSetCompositionStringW", StringMarshalling = StringMarshalling.Utf16)]
    internal static partial int ImmSetCompositionString(nint context, uint index, string text, uint bytes, nint reading, uint readingBytes);

    /// <summary>Native <c>ImmCreateContext</c>.</summary>
    /// <returns>A new, empty input context, or 0.</returns>
    [LibraryImport(Imm32, EntryPoint = "ImmCreateContext")]
    internal static partial nint ImmCreateContext();

    /// <summary>Native <c>ImmAssociateContext</c>.</summary>
    /// <param name="window">The window.</param>
    /// <param name="context">The context the window is to use.</param>
    /// <returns>The context it used before.</returns>
    [LibraryImport(Imm32, EntryPoint = "ImmAssociateContext")]
    internal static partial nint ImmAssociateContext(nint window, nint context);

    /// <summary>Native <c>ImmDestroyContext</c>.</summary>
    /// <param name="context">A context <see cref="ImmCreateContext"/> made.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport(Imm32, EntryPoint = "ImmDestroyContext")]
    internal static partial int ImmDestroyContext(nint context);
}
