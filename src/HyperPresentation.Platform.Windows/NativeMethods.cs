// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using System.Runtime.Versioning;
using HyperPresentation.Platform.Windows.Win32;

namespace HyperPresentation.Platform.Windows;

/// <summary>Source generated entry points of the COM, Shell and UI Automation APIs the Windows platform layer uses, all part of Windows itself.</summary>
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

    /// <summary>The HKEY_CURRENT_USER key.</summary>
    private const int CurrentUser = unchecked((int)0x80000001);

    /// <summary>The RRF_RT_REG_DWORD restriction of <c>RegGetValueW</c>.</summary>
    private const uint OnlyNumbers = 0x10;

    /// <summary>Native <c>CoInitializeEx</c>.</summary>
    /// <param name="reserved">Must be null.</param>
    /// <param name="flags">The threading model.</param>
    /// <returns>An HRESULT.</returns>
    [LibraryImport("ole32.dll", EntryPoint = "CoInitializeEx")]
    internal static partial int CoInitializeEx(nint reserved, uint flags);

    /// <summary>Native <c>CoUninitialize</c>.</summary>
    [LibraryImport("ole32.dll", EntryPoint = "CoUninitialize")]
    internal static partial void CoUninitialize();

    /// <summary>Native <c>CoCreateInstance</c>.</summary>
    /// <param name="classId">The class.</param>
    /// <param name="outer">The aggregating object, or 0.</param>
    /// <param name="context">Where the object runs.</param>
    /// <param name="interfaceId">The interface wanted.</param>
    /// <param name="instance">Receives the interface.</param>
    /// <returns>An HRESULT.</returns>
    [LibraryImport("ole32.dll", EntryPoint = "CoCreateInstance")]
    internal static partial int CoCreateInstance(in Guid classId, nint outer, uint context, in Guid interfaceId, out nint instance);

    /// <summary>Creates a Shell item for a starting directory.</summary>
    /// <param name="path">The directory path.</param>
    /// <param name="context">The optional bind context.</param>
    /// <param name="interfaceId">The requested interface.</param>
    /// <param name="item">Receives the Shell item.</param>
    /// <returns>An HRESULT.</returns>
    [LibraryImport(Shell32, EntryPoint = "SHCreateItemFromParsingName", StringMarshalling = StringMarshalling.Utf16)]
    internal static partial int CreateShellItem(string path, nint context, in Guid interfaceId, out nint item);

    /// <summary>Native <c>SystemParametersInfoW</c> for a setting that is a Boolean.</summary>
    /// <param name="action">The setting, such as <c>SPI_GETSCREENREADER</c>.</param>
    /// <param name="parameter">A number the setting may use.</param>
    /// <param name="value">Receives the setting's value.</param>
    /// <param name="flags">Whether to save a change; 0 when only reading.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport(User32, EntryPoint = "SystemParametersInfoW")]
    internal static partial int SystemParametersInfo(uint action, uint parameter, out int value, uint flags);

    /// <summary>Native <c>SystemParametersInfoW</c> for a setting that fills a structure.</summary>
    /// <param name="action">The setting.</param>
    /// <param name="parameter">The structure's size.</param>
    /// <param name="value">The first word of the structure.</param>
    /// <param name="flags">0 when only reading.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport(User32, EntryPoint = "SystemParametersInfoW")]
    internal static partial int SystemParametersInfo(uint action, uint parameter, ref uint value, uint flags);

    /// <summary>Gets a COM pointer to an object's interface, for the native functions that take one. The caller must release the pointer.</summary>
    /// <typeparam name="T">The COM interface.</typeparam>
    /// <param name="provider">The object.</param>
    /// <returns>The pointer, counted for the caller.</returns>
    /// <remarks>
    /// This method is unsafe because the generated COM marshaller hands the interface back as a raw pointer, which only this native layer
    /// may hold. It already uses the generated COM interop, <see cref="ComInterfaceMarshaller{T}"/>, but its <c>ConvertToUnmanaged</c>
    /// returns <c>void*</c>, so the cast to <c>nint</c> needs unsafe code. <c>StrategyBasedComWrappers</c> returns only the object's
    /// IUnknown, and picking one interface from it needs the interface's IID, which no generated-interop API exposes without <c>Type.GUID</c>.
    /// </remarks>
    internal static unsafe nint ComPointerOf<T>(T provider)
        where T : class
    {
        var pointer = (byte*)ComInterfaceMarshaller<T>.ConvertToUnmanaged(provider);
        return (nint)pointer;
    }

    /// <summary>Native <c>SetWindowSubclass</c>, which puts a procedure in front of a window's own, so it sees a message first.</summary>
    /// <param name="window">The window.</param>
    /// <param name="procedure">The procedure.</param>
    /// <param name="subclassId">A number that tells this subclass from others on the same procedure.</param>
    /// <param name="referenceData">A value passed back to the procedure.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("comctl32.dll", EntryPoint = "SetWindowSubclass")]
    internal static partial int SetWindowSubclass(nint window, nint procedure, nuint subclassId, nuint referenceData);

    /// <summary>Native <c>RemoveWindowSubclass</c>.</summary>
    /// <param name="window">The window.</param>
    /// <param name="procedure">The procedure.</param>
    /// <param name="subclassId">The number it was added with.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("comctl32.dll", EntryPoint = "RemoveWindowSubclass")]
    internal static partial int RemoveWindowSubclass(nint window, nint procedure, nuint subclassId);

    /// <summary>Native <c>DefSubclassProc</c>, which passes a message on to the next procedure.</summary>
    /// <param name="window">The window.</param>
    /// <param name="message">The message.</param>
    /// <param name="wordParameter">The first parameter.</param>
    /// <param name="longParameter">The second parameter.</param>
    /// <returns>The result of the window's own procedure.</returns>
    [LibraryImport("comctl32.dll", EntryPoint = "DefSubclassProc")]
    internal static partial nint DefSubclassProc(nint window, uint message, nuint wordParameter, nint longParameter);

    /// <summary>Native <c>UiaReturnRawElementProvider</c>, which answers a <c>WM_GETOBJECT</c> with a provider.</summary>
    /// <param name="window">The window.</param>
    /// <param name="wordParameter">The message's first parameter.</param>
    /// <param name="longParameter">The message's second parameter.</param>
    /// <param name="provider">The provider's <c>IRawElementProviderSimple</c>, or null to disconnect the window's providers.</param>
    /// <returns>The result to return from the message.</returns>
    [LibraryImport("uiautomationcore.dll", EntryPoint = "UiaReturnRawElementProvider")]
    internal static partial nint UiaReturnRawElementProvider(nint window, nuint wordParameter, nint longParameter, nint provider);

    /// <summary>Native <c>UiaHostProviderFromHwnd</c>.</summary>
    /// <param name="window">The window.</param>
    /// <param name="provider">Receives the provider UI Automation makes for the window.</param>
    /// <returns>An HRESULT.</returns>
    [LibraryImport("uiautomationcore.dll", EntryPoint = "UiaHostProviderFromHwnd")]
    internal static partial int UiaHostProviderFromHwnd(nint window, out nint provider);

    /// <summary>Native <c>UiaClientsAreListening</c>.</summary>
    /// <returns>Nonzero when a client such as a screen reader has asked for events.</returns>
    [LibraryImport("uiautomationcore.dll", EntryPoint = "UiaClientsAreListening")]
    internal static partial int UiaClientsAreListening();

    /// <summary>Native <c>UiaRaiseAutomationEvent</c>.</summary>
    /// <param name="provider">The element's <c>IRawElementProviderSimple</c>.</param>
    /// <param name="eventId">The event.</param>
    /// <returns>An HRESULT.</returns>
    [LibraryImport("uiautomationcore.dll", EntryPoint = "UiaRaiseAutomationEvent")]
    internal static partial int UiaRaiseAutomationEvent(nint provider, int eventId);

    /// <summary>Native <c>UiaRaiseAutomationPropertyChangedEvent</c>.</summary>
    /// <param name="provider">The element's <c>IRawElementProviderSimple</c>.</param>
    /// <param name="propertyId">The property.</param>
    /// <param name="oldValue">The value before.</param>
    /// <param name="newValue">The value after.</param>
    /// <returns>An HRESULT.</returns>
    [LibraryImport("uiautomationcore.dll", EntryPoint = "UiaRaiseAutomationPropertyChangedEvent")]
    internal static partial int UiaRaiseAutomationPropertyChangedEvent(nint provider, int propertyId, Accessibility.Uia.ComVariant oldValue, Accessibility.Uia.ComVariant newValue);

    /// <summary>Native <c>UiaRaiseNotificationEvent</c>, which has a screen reader speak a message. Windows 10 version 1709 and later have it.</summary>
    /// <param name="provider">The element the message is about.</param>
    /// <param name="notificationKind">What kind of thing happened.</param>
    /// <param name="notificationProcessing">How the message joins the ones still waiting to be spoken.</param>
    /// <param name="displayString">The words, as a BSTR.</param>
    /// <param name="activityId">A name for the kind of message, as a BSTR.</param>
    /// <returns>An HRESULT.</returns>
    [LibraryImport("uiautomationcore.dll", EntryPoint = "UiaRaiseNotificationEvent")]
    internal static partial int UiaRaiseNotificationEvent(nint provider, int notificationKind, int notificationProcessing, nint displayString, nint activityId);

    /// <summary>Native <c>UiaRaiseStructureChangedEvent</c>.</summary>
    /// <param name="provider">The element whose children changed.</param>
    /// <param name="changeType">How they changed.</param>
    /// <param name="runtimeId">A pointer to the runtime identifier of the changed child, or null.</param>
    /// <param name="runtimeIdLength">The length of the identifier.</param>
    /// <returns>An HRESULT.</returns>
    [LibraryImport("uiautomationcore.dll", EntryPoint = "UiaRaiseStructureChangedEvent")]
    internal static partial int UiaRaiseStructureChangedEvent(nint provider, int changeType, nint runtimeId, int runtimeIdLength);

    /// <summary>Native <c>UiaGetReservedNotSupportedValue</c>, the value a provider returns for an attribute it does not support.</summary>
    /// <param name="value">Receives the object.</param>
    /// <returns>An HRESULT.</returns>
    [LibraryImport("uiautomationcore.dll", EntryPoint = "UiaGetReservedNotSupportedValue")]
    internal static partial int UiaGetReservedNotSupportedValue(out nint value);

    /// <summary>Native <c>SafeArrayCreateVector</c>.</summary>
    /// <param name="type">The element type, such as <c>VT_I4</c>.</param>
    /// <param name="lowerBound">The first index.</param>
    /// <param name="count">The number of elements.</param>
    /// <returns>The <c>SAFEARRAY</c>, or null.</returns>
    [LibraryImport("oleaut32.dll", EntryPoint = "SafeArrayCreateVector")]
    internal static partial nint SafeArrayCreateVector(ushort type, int lowerBound, uint count);

    /// <summary>Native <c>SafeArrayPutElement</c> for an array of 32 bit integers.</summary>
    /// <param name="array">The array.</param>
    /// <param name="index">The index of the element.</param>
    /// <param name="element">The element.</param>
    /// <returns>An HRESULT.</returns>
    [LibraryImport("oleaut32.dll", EntryPoint = "SafeArrayPutElement")]
    internal static partial int SafeArrayPutElement(nint array, in int index, in int element);

    /// <summary>Native <c>SafeArrayPutElement</c> for an array of 64 bit floats.</summary>
    /// <param name="array">The array.</param>
    /// <param name="index">The index of the element.</param>
    /// <param name="element">The element.</param>
    /// <returns>An HRESULT.</returns>
    [LibraryImport("oleaut32.dll", EntryPoint = "SafeArrayPutElement")]
    internal static partial int SafeArrayPutElement(nint array, in int index, in double element);

    /// <summary>Native <c>SafeArrayPutElement</c> for an array of objects.</summary>
    /// <param name="array">The array.</param>
    /// <param name="index">The index of the element.</param>
    /// <param name="element">The object's pointer, which the array counts.</param>
    /// <returns>An HRESULT.</returns>
    [LibraryImport("oleaut32.dll", EntryPoint = "SafeArrayPutElement")]
    internal static partial int SafeArrayPutUnknown(nint array, in int index, nint element);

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

    /// <summary>Native <c>GetUserDefaultLocaleName</c>.</summary>
    /// <param name="name">The first character of the buffer.</param>
    /// <param name="length">The characters the buffer holds.</param>
    /// <returns>The characters written, with the ending zero, or 0 on failure.</returns>
    [LibraryImport(Kernel32, EntryPoint = "GetUserDefaultLocaleName")]
    internal static partial int GetUserDefaultLocaleName(ref ushort name, int length);

    /// <summary>Native <c>GetSystemPowerStatus</c>.</summary>
    /// <param name="status">The first byte of a SYSTEM_POWER_STATUS structure.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport(Kernel32, EntryPoint = "GetSystemPowerStatus")]
    internal static partial int GetSystemPowerStatus(ref byte status);

    /// <summary>Reads a DWORD of the current user's registry.</summary>
    /// <param name="key">The key.</param>
    /// <param name="value">The value's name.</param>
    /// <param name="number">Receives the number.</param>
    /// <param name="size">The bytes of the number.</param>
    /// <returns>0 on success.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int ReadCurrentUserNumber(string key, string value, out uint number, ref uint size) =>
        RegGetValue(CurrentUser, key, value, OnlyNumbers, 0, out number, ref size);

    /// <summary>Native <c>RegGetValueW</c>.</summary>
    /// <param name="root">The open key.</param>
    /// <param name="key">The key under it.</param>
    /// <param name="value">The value's name.</param>
    /// <param name="flags">The types allowed.</param>
    /// <param name="type">Receives the type, or 0.</param>
    /// <param name="data">Receives the number.</param>
    /// <param name="size">The bytes of the number.</param>
    /// <returns>0 on success.</returns>
    [LibraryImport("advapi32.dll", EntryPoint = "RegGetValueW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int RegGetValue(nint root, string key, string value, uint flags, nint type, out uint data, ref uint size);
}
