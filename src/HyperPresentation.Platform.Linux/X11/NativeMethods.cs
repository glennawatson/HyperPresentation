// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>Source generated entry points of Xlib (libX11, loaded at run time) for the window platform layer.</summary>
internal static partial class NativeMethods
{
    /// <summary>
    /// The native library's file name. The versioned name is the one the runtime package installs; only the development package
    /// adds the bare name.
    /// </summary>
    internal const string Library = "libX11.so.6";

    /// <summary>Native <c>XOpenDisplay</c>.</summary>
    /// <param name="name">The UTF-8 display name with a terminator.</param>
    /// <returns>The display, which is invalid when none can be opened.</returns>
    [LibraryImport(Library, EntryPoint = "XOpenDisplay")]
    internal static partial nint XOpenDisplay(ReadOnlySpan<byte> name);

    /// <summary>Native <c>XOpenDisplay</c> for the default display.</summary>
    /// <param name="name">The display name, always 0 for the default.</param>
    /// <returns>The display, which is invalid when none can be opened.</returns>
    [LibraryImport(Library, EntryPoint = "XOpenDisplay")]
    internal static partial nint XOpenDefaultDisplay(nint name);

    /// <summary>Native <c>XCloseDisplay</c>, called when the window is let go.</summary>
    /// <param name="display">The raw display.</param>
    /// <returns>The status.</returns>
    [LibraryImport(Library, EntryPoint = "XCloseDisplay")]
    internal static partial int XCloseDisplay(nint display);

    /// <summary>Native <c>XDefaultScreen</c>.</summary>
    /// <param name="display">The display.</param>
    /// <returns>The screen number.</returns>
    [LibraryImport(Library, EntryPoint = "XDefaultScreen")]
    internal static partial int XDefaultScreen(nint display);

    /// <summary>Native <c>XRootWindow</c>.</summary>
    /// <param name="display">The display.</param>
    /// <param name="screen">The screen.</param>
    /// <returns>The root window id.</returns>
    [LibraryImport(Library, EntryPoint = "XRootWindow")]
    internal static partial nint XRootWindow(nint display, int screen);

    /// <summary>Native <c>XDefaultVisual</c>.</summary>
    /// <param name="display">The display.</param>
    /// <param name="screen">The screen.</param>
    /// <returns>The visual.</returns>
    [LibraryImport(Library, EntryPoint = "XDefaultVisual")]
    internal static partial nint XDefaultVisual(nint display, int screen);

    /// <summary>Native <c>XDefaultDepth</c>.</summary>
    /// <param name="display">The display.</param>
    /// <param name="screen">The screen.</param>
    /// <returns>The depth in bits.</returns>
    [LibraryImport(Library, EntryPoint = "XDefaultDepth")]
    internal static partial int XDefaultDepth(nint display, int screen);

    /// <summary>Native <c>XCreateSimpleWindow</c>.</summary>
    /// <param name="display">The display.</param>
    /// <param name="parent">The parent window.</param>
    /// <param name="x">The left edge.</param>
    /// <param name="y">The top edge.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="borderWidth">The border width.</param>
    /// <param name="border">The border pixel.</param>
    /// <param name="background">The background pixel.</param>
    /// <returns>The window id.</returns>
    [LibraryImport(Library, EntryPoint = "XCreateSimpleWindow")]
    internal static partial nint XCreateSimpleWindow(nint display, nint parent, int x, int y, uint width, uint height, uint borderWidth, nuint border, nuint background);

    /// <summary>Native <c>XDestroyWindow</c>.</summary>
    /// <param name="display">The display.</param>
    /// <param name="window">The window.</param>
    /// <returns>The status.</returns>
    [LibraryImport(Library, EntryPoint = "XDestroyWindow")]
    internal static partial int XDestroyWindow(nint display, nint window);

    /// <summary>Native <c>XResizeWindow</c>.</summary>
    /// <param name="display">The display.</param>
    /// <param name="window">The window.</param>
    /// <param name="width">The new width in pixels.</param>
    /// <param name="height">The new height in pixels.</param>
    /// <returns>The status.</returns>
    [LibraryImport(Library, EntryPoint = "XResizeWindow")]
    internal static partial int XResizeWindow(nint display, nint window, uint width, uint height);

    /// <summary>Native <c>XMapWindow</c>.</summary>
    /// <param name="display">The display.</param>
    /// <param name="window">The window.</param>
    /// <returns>The status.</returns>
    [LibraryImport(Library, EntryPoint = "XMapWindow")]
    internal static partial int XMapWindow(nint display, nint window);

    /// <summary>Native <c>XSelectInput</c>.</summary>
    /// <param name="display">The display.</param>
    /// <param name="window">The window.</param>
    /// <param name="mask">The event mask.</param>
    /// <returns>The status.</returns>
    [LibraryImport(Library, EntryPoint = "XSelectInput")]
    internal static partial int XSelectInput(nint display, nint window, nint mask);

    /// <summary>Native <c>XMaxRequestSize</c>.</summary>
    /// <param name="display">The display.</param>
    /// <returns>The longest request, in 32-bit units.</returns>
    [LibraryImport(Library, EntryPoint = "XMaxRequestSize")]
    internal static partial nint XMaxRequestSize(nint display);

    /// <summary>Native <c>XExtendedMaxRequestSize</c>.</summary>
    /// <param name="display">The display.</param>
    /// <returns>The longest request with the big requests extension, in 32-bit units, or 0 without it.</returns>
    [LibraryImport(Library, EntryPoint = "XExtendedMaxRequestSize")]
    internal static partial nint XExtendedMaxRequestSize(nint display);

    /// <summary>Native <c>XStoreName</c>.</summary>
    /// <param name="display">The display.</param>
    /// <param name="window">The window.</param>
    /// <param name="name">The UTF-8 title with a terminator.</param>
    /// <returns>The status.</returns>
    [LibraryImport(Library, EntryPoint = "XStoreName")]
    internal static partial int XStoreName(nint display, nint window, ReadOnlySpan<byte> name);

    /// <summary>Native <c>XInternAtom</c>.</summary>
    /// <param name="display">The display.</param>
    /// <param name="name">The UTF-8 atom name with a terminator.</param>
    /// <param name="onlyIfExists">Whether to refuse making a new atom.</param>
    /// <returns>The atom.</returns>
    [LibraryImport(Library, EntryPoint = "XInternAtom")]
    internal static partial nint XInternAtom(nint display, ReadOnlySpan<byte> name, int onlyIfExists);

    /// <summary>Native <c>XSetWMProtocols</c>.</summary>
    /// <param name="display">The display.</param>
    /// <param name="window">The window.</param>
    /// <param name="protocols">The atoms.</param>
    /// <param name="count">The atom count.</param>
    /// <returns>The status.</returns>
    [LibraryImport(Library, EntryPoint = "XSetWMProtocols")]
    internal static partial int XSetWMProtocols(nint display, nint window, ReadOnlySpan<nint> protocols, int count);

    /// <summary>Native <c>XPending</c>.</summary>
    /// <param name="display">The display.</param>
    /// <returns>The number of queued events.</returns>
    [LibraryImport(Library, EntryPoint = "XPending")]
    internal static partial int XPending(nint display);

    /// <summary>Native <c>XNextEvent</c>.</summary>
    /// <param name="display">The display.</param>
    /// <param name="xevent">Receives the event, at least 192 bytes.</param>
    /// <returns>The status.</returns>
    [LibraryImport(Library, EntryPoint = "XNextEvent")]
    internal static partial int XNextEvent(nint display, Span<byte> xevent);

    /// <summary>Native <c>XCreateGC</c>.</summary>
    /// <param name="display">The display.</param>
    /// <param name="drawable">The drawable.</param>
    /// <param name="mask">The value mask.</param>
    /// <param name="values">The address of the values, or 0.</param>
    /// <returns>The graphics context.</returns>
    [LibraryImport(Library, EntryPoint = "XCreateGC")]
    internal static partial nint XCreateGC(nint display, nint drawable, nuint mask, nint values);

    /// <summary>Native <c>XFreeGC</c>.</summary>
    /// <param name="display">The display.</param>
    /// <param name="gc">The graphics context.</param>
    /// <returns>The status.</returns>
    [LibraryImport(Library, EntryPoint = "XFreeGC")]
    internal static partial int XFreeGC(nint display, nint gc);

    /// <summary>Native <c>XCreateImage</c>.</summary>
    /// <param name="display">The display.</param>
    /// <param name="visual">The visual.</param>
    /// <param name="depth">The depth.</param>
    /// <param name="format">2 for ZPixmap.</param>
    /// <param name="offset">The offset.</param>
    /// <param name="data">The address of the pixel memory, which the image keeps until it is destroyed.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="bitmapPad">The scan line padding in bits.</param>
    /// <param name="bytesPerLine">The bytes per line.</param>
    /// <returns>The image.</returns>
    [LibraryImport(Library, EntryPoint = "XCreateImage")]
    internal static partial nint XCreateImage(nint display, nint visual, uint depth, int format, int offset, nint data, uint width, uint height, int bitmapPad, int bytesPerLine);

    /// <summary>Native <c>XPutImage</c>.</summary>
    /// <param name="display">The display.</param>
    /// <param name="drawable">The drawable.</param>
    /// <param name="gc">The graphics context.</param>
    /// <param name="image">The image.</param>
    /// <param name="sourceX">The source left edge.</param>
    /// <param name="sourceY">The source top edge.</param>
    /// <param name="destinationX">The destination left edge.</param>
    /// <param name="destinationY">The destination top edge.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <returns>The status.</returns>
    [LibraryImport(Library, EntryPoint = "XPutImage")]
    internal static partial int XPutImage(nint display, nint drawable, nint gc, nint image, int sourceX, int sourceY, int destinationX, int destinationY, uint width, uint height);

    /// <summary>Native <c>XDestroyImage</c>, which frees the image and its pixel memory.</summary>
    /// <param name="image">The image.</param>
    /// <returns>The status.</returns>
    [LibraryImport(Library, EntryPoint = "XDestroyImage")]
    internal static partial int XDestroyImage(nint image);

    /// <summary>Native <c>XDefaultScreenOfDisplay</c>.</summary>
    /// <param name="display">The display.</param>
    /// <returns>The Screen structure of the default screen.</returns>
    [LibraryImport(Library, EntryPoint = "XDefaultScreenOfDisplay")]
    internal static partial nint XDefaultScreenOfDisplay(nint display);

    /// <summary>Native <c>XDisplayOfScreen</c>.</summary>
    /// <param name="screen">A Screen structure.</param>
    /// <returns>The display pointer the screen belongs to.</returns>
    [LibraryImport(Library, EntryPoint = "XDisplayOfScreen")]
    internal static partial nint XDisplayOfScreen(nint screen);

    /// <summary>Native <c>XTranslateCoordinates</c>.</summary>
    /// <param name="display">The display.</param>
    /// <param name="source">The window the point is in.</param>
    /// <param name="destination">The window the point is wanted in, such as the root window for the screen.</param>
    /// <param name="sourceX">The x in the source window.</param>
    /// <param name="sourceY">The y in the source window.</param>
    /// <param name="destinationX">Receives the x in the destination window.</param>
    /// <param name="destinationY">Receives the y in the destination window.</param>
    /// <param name="child">Receives the child window that holds the point, or 0.</param>
    /// <returns>Nonzero when both windows are on the same screen.</returns>
    [LibraryImport(Library, EntryPoint = "XTranslateCoordinates")]
    internal static partial int XTranslateCoordinates(nint display, nint source, nint destination, int sourceX, int sourceY, out int destinationX, out int destinationY, out nint child);

    /// <summary>Native <c>XSync</c>.</summary>
    /// <param name="display">The display.</param>
    /// <param name="discard">Whether to drop queued events.</param>
    /// <returns>Unused.</returns>
    [LibraryImport(Library, EntryPoint = "XSync")]
    internal static partial int XSync(nint display, int discard);

    /// <summary>Native <c>XQLength</c>.</summary>
    /// <param name="display">The display.</param>
    /// <returns>The events waiting in the queue.</returns>
    [LibraryImport(Library, EntryPoint = "XQLength")]
    internal static partial int XQLength(nint display);

    /// <summary>Native <c>XPutBackEvent</c>.</summary>
    /// <param name="display">The display.</param>
    /// <param name="xevent">The event to put at the head of the queue.</param>
    /// <returns>Unused.</returns>
    [LibraryImport(Library, EntryPoint = "XPutBackEvent")]
    internal static partial int XPutBackEvent(nint display, ReadOnlySpan<byte> xevent);

    /// <summary>Native <c>XSetIOErrorHandler</c>.</summary>
    /// <param name="handler">The handler.</param>
    /// <returns>The handler before.</returns>
    [LibraryImport(Library, EntryPoint = "XSetIOErrorHandler")]
    internal static partial nint XSetIOErrorHandler(nint handler);

    /// <summary>Native <c>XSetIOErrorExitHandler</c>, of libX11 1.7 and later.</summary>
    /// <param name="display">The display.</param>
    /// <param name="handler">Run in place of ending the process.</param>
    /// <param name="data">Handed to the handler.</param>
    [LibraryImport(Library, EntryPoint = "XSetIOErrorExitHandler")]
    internal static partial void XSetIOErrorExitHandler(nint display, nint handler, nint data);

    /// <summary>Native <c>XConnectionNumber</c>.</summary>
    /// <param name="display">The display.</param>
    /// <returns>The file descriptor of the connection to the X server.</returns>
    [LibraryImport(Library, EntryPoint = "XConnectionNumber")]
    internal static partial int XConnectionNumber(nint display);

    /// <summary>Native <c>XLookupKeysym</c>.</summary>
    /// <param name="keyEvent">The XKeyEvent.</param>
    /// <param name="index">The column of the key map: 0 for the key without Shift.</param>
    /// <returns>The key symbol, or 0 when the key has none.</returns>
    [LibraryImport(Library, EntryPoint = "XLookupKeysym")]
    internal static partial nuint XLookupKeysym(ReadOnlySpan<byte> keyEvent, int index);

    /// <summary>Native <c>XResourceManagerString</c>.</summary>
    /// <param name="display">The display.</param>
    /// <returns>The address of the desktop's resource text as it was when the display opened, owned by Xlib, or 0.</returns>
    [LibraryImport(Library, EntryPoint = "XResourceManagerString")]
    internal static partial nint XResourceManagerString(nint display);

    /// <summary>Native <c>XrmInitialize</c>.</summary>
    [LibraryImport(Library, EntryPoint = "XrmInitialize")]
    internal static partial void XrmInitialize();

    /// <summary>Native <c>XrmGetStringDatabase</c>.</summary>
    /// <param name="data">The resource text, with a terminator.</param>
    /// <returns>A new database.</returns>
    [LibraryImport(Library, EntryPoint = "XrmGetStringDatabase")]
    internal static partial nint XrmGetStringDatabase(ReadOnlySpan<byte> data);

    /// <summary>Native <c>XrmSetDatabase</c>.</summary>
    /// <param name="display">The display.</param>
    /// <param name="database">The database Xlib is to answer the display's settings from, or 0.</param>
    [LibraryImport(Library, EntryPoint = "XrmSetDatabase")]
    internal static partial void XrmSetDatabase(nint display, nint database);

    /// <summary>Native <c>XrmDestroyDatabase</c>.</summary>
    /// <param name="database">The database.</param>
    [LibraryImport(Library, EntryPoint = "XrmDestroyDatabase")]
    internal static partial void XrmDestroyDatabase(nint database);

    /// <summary>Native <c>XLookupString</c>.</summary>
    /// <param name="keyEvent">The XKeyEvent.</param>
    /// <param name="buffer">Receives the Latin-1 characters of the key.</param>
    /// <param name="capacity">The size of the buffer.</param>
    /// <param name="symbol">Receives the key symbol with Shift and the locks applied.</param>
    /// <param name="status">The address of the compose status, or 0.</param>
    /// <returns>The number of characters written.</returns>
    [LibraryImport(Library, EntryPoint = "XLookupString")]
    internal static partial int XLookupString(ReadOnlySpan<byte> keyEvent, Span<byte> buffer, int capacity, out nuint symbol, nint status);

    /// <summary>Native <c>XSetSelectionOwner</c>.</summary>
    /// <param name="display">The display.</param>
    /// <param name="selection">The selection atom.</param>
    /// <param name="owner">The window that owns the selection from now on.</param>
    /// <param name="time">The time of the event that caused it, or 0 for now.</param>
    /// <returns>The status.</returns>
    [LibraryImport(Library, EntryPoint = "XSetSelectionOwner")]
    internal static partial int XSetSelectionOwner(nint display, nint selection, nint owner, nint time);

    /// <summary>Native <c>XGetSelectionOwner</c>.</summary>
    /// <param name="display">The display.</param>
    /// <param name="selection">The selection atom.</param>
    /// <returns>The window that owns the selection, or 0 when nothing does.</returns>
    [LibraryImport(Library, EntryPoint = "XGetSelectionOwner")]
    internal static partial nint XGetSelectionOwner(nint display, nint selection);

    /// <summary>Native <c>XConvertSelection</c>.</summary>
    /// <param name="display">The display.</param>
    /// <param name="selection">The selection atom.</param>
    /// <param name="target">The type wanted.</param>
    /// <param name="property">The property the owner writes the data into.</param>
    /// <param name="requestor">The window that gets the property.</param>
    /// <param name="time">The time of the event that caused it, or 0 for now.</param>
    /// <returns>The status.</returns>
    [LibraryImport(Library, EntryPoint = "XConvertSelection")]
    internal static partial int XConvertSelection(nint display, nint selection, nint target, nint property, nint requestor, nint time);

    /// <summary>Native <c>XCheckTypedWindowEvent</c>.</summary>
    /// <param name="display">The display.</param>
    /// <param name="window">The window.</param>
    /// <param name="type">The event type wanted.</param>
    /// <param name="xevent">Receives the event, at least 192 bytes.</param>
    /// <returns>Nonzero when an event of the type was waiting and was taken from the queue.</returns>
    [LibraryImport(Library, EntryPoint = "XCheckTypedWindowEvent")]
    internal static partial int XCheckTypedWindowEvent(nint display, nint window, int type, Span<byte> xevent);

    /// <summary>Native <c>XGetWindowProperty</c>.</summary>
    /// <param name="display">The display.</param>
    /// <param name="window">The window.</param>
    /// <param name="property">The property atom.</param>
    /// <param name="offset">Where to start, in 32-bit units.</param>
    /// <param name="length">How much to read, in 32-bit units.</param>
    /// <param name="delete">Whether the property is removed once read.</param>
    /// <param name="requestType">The type wanted, or 0 for any.</param>
    /// <param name="type">Receives the type.</param>
    /// <param name="format">Receives the bits of one element.</param>
    /// <param name="count">Receives the number of elements.</param>
    /// <param name="remaining">Receives the bytes left unread.</param>
    /// <param name="data">Receives the data, which <see cref="XFree"/> releases.</param>
    /// <returns>0 on success.</returns>
    [LibraryImport(Library, EntryPoint = "XGetWindowProperty")]
    internal static partial int XGetWindowProperty(
        nint display,
        nint window,
        nint property,
        nint offset,
        nint length,
        int delete,
        nint requestType,
        out nint type,
        out int format,
        out nuint count,
        out nuint remaining,
        out nint data);

    /// <summary>Native <c>XQueryTree</c>.</summary>
    /// <param name="display">The display.</param>
    /// <param name="window">The window.</param>
    /// <param name="root">Receives the root window.</param>
    /// <param name="parent">Receives the parent.</param>
    /// <param name="children">Receives the children, which <see cref="XFree"/> releases.</param>
    /// <param name="count">Receives the number of children.</param>
    /// <returns>0 on failure.</returns>
    [LibraryImport(Library, EntryPoint = "XQueryTree")]
    internal static partial int XQueryTree(nint display, nint window, out nint root, out nint parent, out nint children, out uint count);

    /// <summary>Native <c>XFree</c>.</summary>
    /// <param name="data">Memory Xlib allocated.</param>
    /// <returns>The status.</returns>
    [LibraryImport(Library, EntryPoint = "XFree")]
    internal static partial int XFree(nint data);

    /// <summary>Native <c>XChangeProperty</c>.</summary>
    /// <param name="display">The display.</param>
    /// <param name="window">The window that gets the property.</param>
    /// <param name="property">The property atom.</param>
    /// <param name="type">The type atom.</param>
    /// <param name="format">The bits of one element: 8, 16 or 32.</param>
    /// <param name="mode">How the data joins what is there: 0 replaces it.</param>
    /// <param name="data">The elements. Elements of format 32 are C longs.</param>
    /// <param name="count">The number of elements.</param>
    /// <returns>The status.</returns>
    [LibraryImport(Library, EntryPoint = "XChangeProperty")]
    internal static partial int XChangeProperty(nint display, nint window, nint property, nint type, int format, int mode, ReadOnlySpan<byte> data, int count);

    /// <summary>Native <c>setlocale</c> of the C library.</summary>
    /// <param name="category">The category.</param>
    /// <param name="locale">The locale name, empty for the environment's.</param>
    /// <returns>The name set, or 0 when it was refused.</returns>
    [LibraryImport("libc.so.6", EntryPoint = "setlocale")]
    internal static partial nint SetLocale(int category, ReadOnlySpan<byte> locale);

    /// <summary>Native <c>XSupportsLocale</c>.</summary>
    /// <returns>Nonzero when Xlib supports the current locale.</returns>
    [LibraryImport(Library, EntryPoint = "XSupportsLocale")]
    internal static partial int XSupportsLocale();

    /// <summary>Native <c>XSetLocaleModifiers</c>.</summary>
    /// <param name="modifiers">The modifiers, empty for the environment's.</param>
    /// <returns>Unused.</returns>
    [LibraryImport(Library, EntryPoint = "XSetLocaleModifiers")]
    internal static partial nint XSetLocaleModifiers(ReadOnlySpan<byte> modifiers);

    /// <summary>Native <c>XOpenIM</c>.</summary>
    /// <param name="display">The display.</param>
    /// <param name="database">The resource database, 0 for none.</param>
    /// <param name="resourceName">The resource name, 0 for none.</param>
    /// <param name="resourceClass">The resource class, 0 for none.</param>
    /// <returns>The input method, or 0.</returns>
    [LibraryImport(Library, EntryPoint = "XOpenIM")]
    internal static partial nint XOpenIM(nint display, nint database, nint resourceName, nint resourceClass);

    /// <summary>Native <c>XCloseIM</c>.</summary>
    /// <param name="method">The input method.</param>
    /// <returns>Unused.</returns>
    [LibraryImport(Library, EntryPoint = "XCloseIM")]
    internal static partial int XCloseIM(nint method);

    /// <summary>Native <c>XCreateIC</c>, which is variadic; three name and value pairs and the closing zero are passed, all pointer sized.</summary>
    /// <param name="method">The input method.</param>
    /// <param name="styleName">The name of the input style value.</param>
    /// <param name="style">The style.</param>
    /// <param name="clientName">The name of the client window value.</param>
    /// <param name="client">The client window.</param>
    /// <param name="focusName">The name of the focus window value.</param>
    /// <param name="focus">The focus window.</param>
    /// <param name="end">Zero.</param>
    /// <returns>The input context, or 0.</returns>
    [LibraryImport(Library, EntryPoint = "XCreateIC")]
    internal static partial nint XCreateIC(
        nint method,
        ReadOnlySpan<byte> styleName,
        nint style,
        ReadOnlySpan<byte> clientName,
        nint client,
        ReadOnlySpan<byte> focusName,
        nint focus,
        nint end);

    /// <summary>Native <c>XCreateIC</c> with four name and value pairs and the closing zero.</summary>
    /// <param name="method">The input method.</param>
    /// <param name="styleName">The name of the input style value.</param>
    /// <param name="style">The style.</param>
    /// <param name="clientName">The name of the client window value.</param>
    /// <param name="client">The client window.</param>
    /// <param name="focusName">The name of the focus window value.</param>
    /// <param name="focus">The focus window.</param>
    /// <param name="attributesName">The name of the preedit attributes value.</param>
    /// <param name="attributes">The nested list of preedit attributes.</param>
    /// <param name="end">Zero.</param>
    /// <returns>The input context, or 0.</returns>
    [LibraryImport(Library, EntryPoint = "XCreateIC")]
    internal static partial nint XCreateIC(
        nint method,
        ReadOnlySpan<byte> styleName,
        nint style,
        ReadOnlySpan<byte> clientName,
        nint client,
        ReadOnlySpan<byte> focusName,
        nint focus,
        ReadOnlySpan<byte> attributesName,
        nint attributes,
        nint end);

    /// <summary>Native <c>XDestroyIC</c>.</summary>
    /// <param name="context">The input context.</param>
    [LibraryImport(Library, EntryPoint = "XDestroyIC")]
    internal static partial void XDestroyIC(nint context);

    /// <summary>Native <c>XVaCreateNestedList</c> with the four preedit callbacks and the closing zero.</summary>
    /// <param name="unused">Zero.</param>
    /// <param name="startName">The name of the start callback value.</param>
    /// <param name="start">The XIMCallback: client data then procedure.</param>
    /// <param name="doneName">The name of the done callback value.</param>
    /// <param name="done">The XIMCallback.</param>
    /// <param name="drawName">The name of the draw callback value.</param>
    /// <param name="draw">The XIMCallback.</param>
    /// <param name="caretName">The name of the caret callback value.</param>
    /// <param name="caret">The XIMCallback.</param>
    /// <param name="end">Zero.</param>
    /// <returns>The list, which <c>XFree</c> releases. It points at the callbacks, which must stay where they are while it is used.</returns>
    [LibraryImport(Library, EntryPoint = "XVaCreateNestedList")]
    internal static partial nint XVaCreateNestedList(
        int unused,
        ReadOnlySpan<byte> startName,
        ReadOnlySpan<nint> start,
        ReadOnlySpan<byte> doneName,
        ReadOnlySpan<nint> done,
        ReadOnlySpan<byte> drawName,
        ReadOnlySpan<nint> draw,
        ReadOnlySpan<byte> caretName,
        ReadOnlySpan<nint> caret,
        nint end);

    /// <summary>Native <c>XVaCreateNestedList</c>, which is variadic; one name and value pair and the closing zero are passed.</summary>
    /// <param name="unused">Zero.</param>
    /// <param name="name">The value's name.</param>
    /// <param name="value">The value.</param>
    /// <param name="end">Zero.</param>
    /// <returns>The list, which <c>XFree</c> releases.</returns>
    [LibraryImport(Library, EntryPoint = "XVaCreateNestedList")]
    internal static partial nint XVaCreateNestedList(int unused, ReadOnlySpan<byte> name, ReadOnlySpan<byte> value, nint end);

    /// <summary>Native <c>XSetICFocus</c>.</summary>
    /// <param name="context">The input context.</param>
    [LibraryImport(Library, EntryPoint = "XSetICFocus")]
    internal static partial void XSetICFocus(nint context);

    /// <summary>Native <c>XUnsetICFocus</c>.</summary>
    /// <param name="context">The input context.</param>
    [LibraryImport(Library, EntryPoint = "XUnsetICFocus")]
    internal static partial void XUnsetICFocus(nint context);

    /// <summary>Native <c>XSetICValues</c>, which is variadic; one name and value pair and the closing zero are passed.</summary>
    /// <param name="context">The input context.</param>
    /// <param name="name">The value's name.</param>
    /// <param name="value">The value.</param>
    /// <param name="end">Zero.</param>
    /// <returns>0 when the value was set.</returns>
    [LibraryImport(Library, EntryPoint = "XSetICValues")]
    internal static partial nint XSetICValues(nint context, ReadOnlySpan<byte> name, nint value, nint end);

    /// <summary>Native <c>XFilterEvent</c>.</summary>
    /// <param name="xevent">The event.</param>
    /// <param name="window">The window, 0 for the event's own.</param>
    /// <returns>Nonzero when the input method took the event.</returns>
    [LibraryImport(Library, EntryPoint = "XFilterEvent")]
    internal static partial int XFilterEvent(ReadOnlySpan<byte> xevent, nint window);

    /// <summary>Native <c>Xutf8LookupString</c>.</summary>
    /// <param name="context">The input context.</param>
    /// <param name="xevent">The key press.</param>
    /// <param name="buffer">Receives the text.</param>
    /// <param name="length">The room in the buffer.</param>
    /// <param name="keysym">Receives the key symbol.</param>
    /// <param name="status">Receives what was returned.</param>
    /// <returns>The length of the text.</returns>
    [LibraryImport(Library, EntryPoint = "Xutf8LookupString")]
    internal static partial int Xutf8LookupString(nint context, ReadOnlySpan<byte> xevent, Span<byte> buffer, int length, out nint keysym, out int status);

    /// <summary>Native <c>XGrabPointer</c>, which sends every pointer event to one window until it is let go.</summary>
    /// <param name="display">The display.</param>
    /// <param name="window">The window that takes the events.</param>
    /// <param name="ownerEvents">Whether events the client would get anyway go to their usual window.</param>
    /// <param name="eventMask">The pointer events wanted.</param>
    /// <param name="pointerMode">How pointer events are held, 1 for not at all.</param>
    /// <param name="keyboardMode">How keyboard events are held, 1 for not at all.</param>
    /// <param name="confineTo">The window the pointer is kept in, 0 for none.</param>
    /// <param name="cursor">The cursor while grabbed, 0 to keep it.</param>
    /// <param name="time">The time, 0 for now.</param>
    /// <returns>0 when the pointer was taken.</returns>
    [LibraryImport(Library, EntryPoint = "XGrabPointer")]
    internal static partial int XGrabPointer(nint display, nint window, int ownerEvents, uint eventMask, int pointerMode, int keyboardMode, nint confineTo, nint cursor, nint time);

    /// <summary>Native <c>XUngrabPointer</c>.</summary>
    /// <param name="display">The display.</param>
    /// <param name="time">The time, 0 for now.</param>
    /// <returns>Unused.</returns>
    [LibraryImport(Library, EntryPoint = "XUngrabPointer")]
    internal static partial int XUngrabPointer(nint display, nint time);

    /// <summary>Native <c>XQueryPointer</c>.</summary>
    /// <param name="display">The display.</param>
    /// <param name="window">The window the second pair of coordinates is relative to.</param>
    /// <param name="root">The root window the pointer is on.</param>
    /// <param name="child">The child window the pointer is in.</param>
    /// <param name="rootX">The pointer across the screen.</param>
    /// <param name="rootY">The pointer down the screen.</param>
    /// <param name="x">The pointer across the window.</param>
    /// <param name="y">The pointer down the window.</param>
    /// <param name="mask">The buttons and modifiers held.</param>
    /// <returns>Nonzero when the pointer is on the window\x27s screen.</returns>
    [LibraryImport(Library, EntryPoint = "XQueryPointer")]
    internal static partial int XQueryPointer(
        nint display,
        nint window,
        out nint root,
        out nint child,
        out int rootX,
        out int rootY,
        out int x,
        out int y,
        out uint mask);

    /// <summary>Native <c>XMoveWindow</c>.</summary>
    /// <param name="display">The display.</param>
    /// <param name="window">The window.</param>
    /// <param name="x">The place across.</param>
    /// <param name="y">The place down.</param>
    /// <returns>Unused.</returns>
    [LibraryImport(Library, EntryPoint = "XMoveWindow")]
    internal static partial int XMoveWindow(nint display, nint window, int x, int y);

    /// <summary>Native <c>XSetWMNormalHints</c>.</summary>
    /// <param name="display">The display.</param>
    /// <param name="window">The window.</param>
    /// <param name="hints">An XSizeHints.</param>
    [LibraryImport(Library, EntryPoint = "XSetWMNormalHints")]
    internal static partial void XSetWMNormalHints(nint display, nint window, ReadOnlySpan<int> hints);

    /// <summary>Native <c>XSendEvent</c>.</summary>
    /// <param name="display">The display.</param>
    /// <param name="window">The window the event goes to.</param>
    /// <param name="propagate">Whether the event passes to parent windows.</param>
    /// <param name="mask">The event mask, or 0 to send to the client that made the window.</param>
    /// <param name="xevent">The XEvent.</param>
    /// <returns>The status.</returns>
    [LibraryImport(Library, EntryPoint = "XSendEvent")]
    internal static partial int XSendEvent(nint display, nint window, int propagate, nint mask, ReadOnlySpan<byte> xevent);

    /// <summary>Native <c>XCreateFontCursor</c>.</summary>
    /// <param name="display">The display.</param>
    /// <param name="shape">The shape number in the standard cursor font.</param>
    /// <returns>The cursor.</returns>
    [LibraryImport(Library, EntryPoint = "XCreateFontCursor")]
    internal static partial nint XCreateFontCursor(nint display, uint shape);

    /// <summary>Native <c>XDefineCursor</c>.</summary>
    /// <param name="display">The display.</param>
    /// <param name="window">The window.</param>
    /// <param name="cursor">The cursor, or 0 for the parent's cursor.</param>
    /// <returns>The status.</returns>
    [LibraryImport(Library, EntryPoint = "XDefineCursor")]
    internal static partial int XDefineCursor(nint display, nint window, nint cursor);

    /// <summary>Native <c>XSetErrorHandler</c>.</summary>
    /// <param name="handler">The address of the function the library calls for an error that no request waits for. Without one the library ends the process.</param>
    /// <returns>The address of the handler that was set before.</returns>
    [LibraryImport(Library, EntryPoint = "XSetErrorHandler")]
    internal static partial nint XSetErrorHandler(nint handler);

    /// <summary>Native <c>XEHeadOfExtensionList</c>, for a display.</summary>
    /// <param name="display">The display, passed as the union of objects that can hold extension data.</param>
    /// <returns>The address of the display's list of extension data.</returns>
    [LibraryImport(Library, EntryPoint = "XEHeadOfExtensionList")]
    internal static partial nint XEHeadOfExtensionList(nint display);

    /// <summary>Native <c>XAddToExtensionList</c>.</summary>
    /// <param name="head">The address of the list.</param>
    /// <param name="data">The XExtData to add, made with <c>malloc</c> because the library frees it.</param>
    /// <returns>The status.</returns>
    [LibraryImport(Library, EntryPoint = "XAddToExtensionList")]
    internal static partial int XAddToExtensionList(nint head, nint data);

    /// <summary>Native <c>XFindOnExtensionList</c>.</summary>
    /// <param name="head">The address of the list.</param>
    /// <param name="number">The number the data was added with.</param>
    /// <returns>The XExtData, or 0 when the list has none with that number.</returns>
    [LibraryImport(Library, EntryPoint = "XFindOnExtensionList")]
    internal static partial nint XFindOnExtensionList(nint head, int number);

    /// <summary>Native <c>XSaveContext</c>.</summary>
    /// <param name="display">The display, which the library only locks.</param>
    /// <param name="resource">The id the data is kept under.</param>
    /// <param name="context">The context the data is kept under.</param>
    /// <param name="data">The data, which replaces any kept under the same id and context.</param>
    /// <returns>0 on success.</returns>
    [LibraryImport(Library, EntryPoint = "XSaveContext")]
    internal static partial int XSaveContext(nint display, nuint resource, int context, nint data);

    /// <summary>Native <c>XFindContext</c>.</summary>
    /// <param name="display">The display, which the library only locks.</param>
    /// <param name="resource">The id the data is kept under.</param>
    /// <param name="context">The context the data is kept under.</param>
    /// <param name="data">Receives the data.</param>
    /// <returns>0 when the library has data under the id and context.</returns>
    [LibraryImport(Library, EntryPoint = "XFindContext")]
    internal static partial int XFindContext(nint display, nuint resource, int context, out nint data);

    /// <summary>Native <c>XDeleteContext</c>.</summary>
    /// <param name="display">The display, which the library only locks.</param>
    /// <param name="resource">The id the data is kept under.</param>
    /// <param name="context">The context the data is kept under.</param>
    /// <returns>0 on success.</returns>
    [LibraryImport(Library, EntryPoint = "XDeleteContext")]
    internal static partial int XDeleteContext(nint display, nuint resource, int context);

    /// <summary>Native <c>XFlush</c>.</summary>
    /// <param name="display">The display.</param>
    /// <returns>The status.</returns>
    [LibraryImport(Library, EntryPoint = "XFlush")]
    internal static partial int XFlush(nint display);
}
