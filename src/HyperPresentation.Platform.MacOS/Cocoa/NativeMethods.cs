// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>
/// The Core Foundation, Core Graphics and AppKit functions the Cocoa window calls, and <c>objc_msgSend</c> once for each AppKit message shape that <see cref="ObjectiveCMessages"/>
/// has no overload for: those that take or return a <c>CGRect</c> or <c>CGPoint</c> and those with mixed argument types.
/// </summary>
/// <remarks>
/// <para>
/// Every message import is <c>objc_msgSend</c> declared with the exact parameters and result of the method, as Apple's
/// <c>objc/message.h</c> asks; for these blittable signatures the source generator emits a plain <c>DllImport</c>, so each call is a
/// direct, non variadic C call. The library is <c>/usr/lib/libobjc.A.dylib</c> for the reason given on the Metal library's imports.
/// </para>
/// <para>
/// A Mac is Apple silicon, where a <c>CGRect</c> result is four doubles that come back in floating point registers through plain
/// <c>objc_msgSend</c>, as a <c>CGPoint</c> or <c>CGSize</c> does.
/// </para>
/// Internal: these are the raw native entry points, which take any address as an object and a selector and so can corrupt native memory
/// when misused. <c>CocoaWindow</c> and the other public Cocoa types are the types above them.</remarks>
[SupportedOSPlatform("macos26.0")]
internal static partial class NativeMethods
{
    /// <summary>The Objective-C runtime library.</summary>
    private const string ObjectiveC = "/usr/lib/libobjc.A.dylib";

    /// <summary>The Core Graphics framework.</summary>
    private const string CoreGraphics = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics";

    /// <summary>The Core Foundation framework.</summary>
    private const string CoreFoundation = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";

    /// <summary>The AppKit framework.</summary>
    private const string AppKit = "/System/Library/Frameworks/AppKit.framework/AppKit";

    /// <summary>Native <c>CFDataCreate</c>.</summary>
    /// <param name="allocator">The allocator, or 0 for the default.</param>
    /// <param name="bytes">The bytes to copy.</param>
    /// <param name="length">The number of bytes.</param>
    /// <returns>The data object.</returns>
    [LibraryImport(CoreFoundation, EntryPoint = "CFDataCreate")]
    internal static partial nint DataCreate(nint allocator, ReadOnlySpan<byte> bytes, nint length);

    /// <summary>Native <c>CFRetain</c>.</summary>
    /// <param name="value">The object.</param>
    /// <returns>The same object.</returns>
    [LibraryImport(CoreFoundation, EntryPoint = "CFRetain")]
    internal static partial nint Retain(nint value);

    /// <summary>Native <c>CFRelease</c>.</summary>
    /// <param name="value">The object.</param>
    [LibraryImport(CoreFoundation, EntryPoint = "CFRelease")]
    internal static partial void Release(nint value);

    /// <summary>Native <c>CGDataProviderCreateWithCFData</c>.</summary>
    /// <param name="data">The data object.</param>
    /// <returns>The data provider.</returns>
    [LibraryImport(CoreGraphics, EntryPoint = "CGDataProviderCreateWithCFData")]
    internal static partial nint DataProviderCreate(nint data);

    /// <summary>Native <c>CGColorSpaceCreateWithName</c>.</summary>
    /// <param name="name">The name of the colour space, such as <c>kCGColorSpaceSRGB</c>.</param>
    /// <returns>The colour space, which the caller owns.</returns>
    [LibraryImport(CoreGraphics, EntryPoint = "CGColorSpaceCreateWithName")]
    internal static partial nint ColorSpaceCreateWithName(nint name);

    /// <summary>Native <c>CGImageCreate</c>.</summary>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="bitsPerComponent">The bits per channel.</param>
    /// <param name="bitsPerPixel">The bits per pixel.</param>
    /// <param name="bytesPerRow">The bytes per row.</param>
    /// <param name="colorSpace">The colour space.</param>
    /// <param name="bitmapInfo">The channel order and alpha.</param>
    /// <param name="provider">The pixels.</param>
    /// <param name="decode">The decode array, or null.</param>
    /// <param name="shouldInterpolate">Nonzero to smooth when scaled.</param>
    /// <param name="intent">The rendering intent.</param>
    /// <returns>The image.</returns>
    [LibraryImport(CoreGraphics, EntryPoint = "CGImageCreate")]
    internal static partial nint ImageCreate(
        nuint width,
        nuint height,
        nuint bitsPerComponent,
        nuint bitsPerPixel,
        nuint bytesPerRow,
        nint colorSpace,
        uint bitmapInfo,
        nint provider,
        nint decode,
        byte shouldInterpolate,
        int intent);

    /// <summary>Native <c>NSAccessibilityPostNotification</c>.</summary>
    /// <param name="element">The element the notification is about.</param>
    /// <param name="notification">The notification's name.</param>
    [LibraryImport(AppKit, EntryPoint = "NSAccessibilityPostNotification")]
    internal static partial void PostAccessibilityNotification(nint element, nint notification);

    /// <summary>Native <c>NSAccessibilityPostNotificationWithUserInfo</c>.</summary>
    /// <param name="element">The element the notification is about.</param>
    /// <param name="notification">The notification's name.</param>
    /// <param name="userInfo">The dictionary that goes with it.</param>
    [LibraryImport(AppKit, EntryPoint = "NSAccessibilityPostNotificationWithUserInfo")]
    internal static partial void PostAccessibilityNotification(nint element, nint notification, nint userInfo);

    /// <summary>Native <c>objc_msgSend</c> that returns a <c>CGRect</c> whose four doubles come back in floating point registers.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <returns>The rectangle, read from the registers.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial CoreGraphicsRect SendRect(nint receiver, nint selector);

    /// <summary>Native <c>objc_msgSend</c> with a <c>CGRect</c> that returns a <c>CGRect</c>, such as <c>contentRectForFrameRect:</c>.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="rect">The rectangle passed.</param>
    /// <returns>The rectangle returned, read from the registers.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial CoreGraphicsRect SendRect(nint receiver, nint selector, CoreGraphicsRect rect);

    /// <summary>Native <c>objc_msgSend</c> that returns a <c>CGPoint</c>, such as <c>locationInWindow</c>; 16 bytes come back in registers.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <returns>The point.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial CoreGraphicsPoint SendPoint(nint receiver, nint selector);

    /// <summary>Native <c>objc_msgSend</c> that returns an <c>unsigned short</c>, such as <c>keyCode</c>.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <returns>The value.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial ushort SendShort(nint receiver, nint selector);

    /// <summary>Native <c>initWithContentRect:styleMask:backing:defer:</c>.</summary>
    /// <param name="receiver">The allocated window.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="content">Where the content goes, in screen points.</param>
    /// <param name="style">The window's frame and buttons.</param>
    /// <param name="backing">How the window is buffered.</param>
    /// <param name="defer">1 to make the device window only when shown.</param>
    /// <returns>The window.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial nint SendInitWindow(nint receiver, nint selector, CoreGraphicsRect content, nuint style, nuint backing, byte defer);

    /// <summary>Native <c>initWithRect:options:owner:userInfo:</c>.</summary>
    /// <param name="receiver">The allocated tracking area.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="rect">The rectangle tracked.</param>
    /// <param name="options">What is tracked.</param>
    /// <param name="owner">The object told.</param>
    /// <param name="userInfo">The dictionary passed along, or 0.</param>
    /// <returns>The tracking area.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial nint SendInitTrackingArea(nint receiver, nint selector, CoreGraphicsRect rect, nuint options, nint owner, nint userInfo);

    /// <summary>Native <c>otherEventWithType:location:modifierFlags:timestamp:windowNumber:context:subtype:data1:data2:</c>.</summary>
    /// <param name="receiver">The <c>NSEvent</c> class.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="type">The event type.</param>
    /// <param name="location">The location.</param>
    /// <param name="flags">The modifier flags.</param>
    /// <param name="timestamp">The time.</param>
    /// <param name="windowNumber">The window number.</param>
    /// <param name="context">The graphics context, 0.</param>
    /// <param name="subtype">The subtype.</param>
    /// <param name="first">The first data value.</param>
    /// <param name="second">The second data value.</param>
    /// <returns>The autoreleased event.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial nint SendOtherEvent(
        nint receiver,
        nint selector,
        nuint type,
        CoreGraphicsPoint location,
        nuint flags,
        double timestamp,
        nint windowNumber,
        nint context,
        short subtype,
        nint first,
        nint second);

    /// <summary>Native <c>nextEventMatchingMask:untilDate:inMode:dequeue:</c>.</summary>
    /// <param name="receiver">The application.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="mask">The event types to take.</param>
    /// <param name="until">The date the wait ends.</param>
    /// <param name="mode">The run loop mode.</param>
    /// <param name="dequeue">1 to take the event off the queue.</param>
    /// <returns>The autoreleased event, or 0 when none came in time.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial nint SendNextEvent(nint receiver, nint selector, ulong mask, nint until, nint mode, byte dequeue);

    /// <summary>Native <c>objc_msgSend</c> with an object and a <c>BOOL</c> and no result, such as <c>postEvent:atStart:</c>.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="argument">The object argument.</param>
    /// <param name="flag">The <c>BOOL</c> argument.</param>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial void SendVoidObjectBoolean(nint receiver, nint selector, nint argument, byte flag);

    /// <summary>Native <c>objc_msgSend</c> with an object and a <c>BOOL</c> that returns an object, such as <c>fileURLWithPath:isDirectory:</c>.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="argument">The object argument.</param>
    /// <param name="flag">The <c>BOOL</c> argument.</param>
    /// <returns>The result.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial nint SendObjectBoolean(nint receiver, nint selector, nint argument, byte flag);

    /// <summary>Native <c>objc_msgSend</c> with a <c>double</c> that returns an object, such as <c>dateWithTimeIntervalSinceNow:</c>.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="argument">The value.</param>
    /// <returns>The result.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial nint SendDoubleArgument(nint receiver, nint selector, double argument);

    /// <summary>Native <c>objc_msgSend</c> with two objects that returns a <c>BOOL</c>, such as <c>setString:forType:</c>.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="first">The first argument.</param>
    /// <param name="second">The second argument.</param>
    /// <returns>1 for <c>YES</c>.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial byte SendBooleanResult(nint receiver, nint selector, nint first, nint second);

    /// <summary>Native <c>class_addProtocol</c>.</summary>
    /// <param name="type">The class.</param>
    /// <param name="protocol">The protocol.</param>
    /// <returns>1 when added.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = "class_addProtocol")]
    internal static partial byte AddProtocol(nint type, nint protocol);

    /// <summary>Native <c>objc_getProtocol</c>.</summary>
    /// <param name="name">The protocol's name, ending in a null.</param>
    /// <returns>The protocol, or 0.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_getProtocol")]
    internal static partial nint GetProtocol(ReadOnlySpan<byte> name);

    /// <summary>Native <c>dataWithBytes:length:</c>.</summary>
    /// <param name="receiver">The <c>NSData</c> class.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="bytes">The bytes to copy.</param>
    /// <param name="length">The number of bytes.</param>
    /// <returns>The autoreleased data.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial nint SendData(nint receiver, nint selector, ReadOnlySpan<byte> bytes, nuint length);

    /// <summary>Native <c>objc_msgSend</c> with three objects that returns an object, such as <c>beginDraggingSessionWithItems:event:source:</c>.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="first">The first argument.</param>
    /// <param name="second">The second argument.</param>
    /// <param name="third">The third argument.</param>
    /// <returns>The result.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial nint SendThreeObjects(nint receiver, nint selector, nint first, nint second, nint third);

    /// <summary>Native <c>setDraggingFrame:contents:</c>.</summary>
    /// <param name="receiver">The dragging item.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="frame">The frame.</param>
    /// <param name="contents">The image.</param>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial void SendVoidRectObject(nint receiver, nint selector, CoreGraphicsRect frame, nint contents);

    /// <summary>Native <c>arrayWithObjects:count:</c>.</summary>
    /// <param name="receiver">The <c>NSArray</c> class.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="objects">The objects, passed as the address of the first.</param>
    /// <param name="count">The number of objects.</param>
    /// <returns>The autoreleased array.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial nint SendArray(nint receiver, nint selector, ReadOnlySpan<nint> objects, nuint count);

    /// <summary>Native <c>objc_msgSend</c> for <c>addObserver:selector:name:object:</c>.</summary>
    /// <param name="receiver">The notification center.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="observer">The observer.</param>
    /// <param name="action">The method to call.</param>
    /// <param name="name">The notification's name.</param>
    /// <param name="sender">The sender to hear, or 0 for any.</param>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial void SendVoidObserver(nint receiver, nint selector, nint observer, nint action, nint name, nint sender);

    /// <summary>Native <c>objc_msgSend</c> for a setter that takes a rectangle, such as <c>setAccessibilityFrameInParentSpace:</c>.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="rect">The rectangle.</param>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial void SendVoidRect(nint receiver, nint selector, CoreGraphicsRect rect);

    /// <summary>Native <c>objc_msgSend</c> for <c>performSelectorOnMainThread:withObject:waitUntilDone:</c>.</summary>
    /// <param name="receiver">The object to call.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="action">The method to call on the main thread.</param>
    /// <param name="argument">The object passed to it.</param>
    /// <param name="wait">1 to wait for the call to finish, 0 to go on.</param>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial void SendVoidOnMainThread(nint receiver, nint selector, nint action, nint argument, nint wait);
}
