// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>
/// The calls that show a CPU frame. The macOS bindings make a managed object for every data provider and image, and a frame needs a
/// new one of each, so a frame is shown through these instead and allocates nothing. Everything else goes through the bindings.
/// </summary>
internal static unsafe partial class NativeMethods
{
    /// <summary>The Objective-C runtime library.</summary>
    private const string ObjectiveC = "/usr/lib/libobjc.A.dylib";

    /// <summary>The Core Graphics framework.</summary>
    private const string CoreGraphics = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics";

    /// <summary>The Core Foundation framework.</summary>
    private const string CoreFoundation = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";

    /// <summary>Native <c>objc_msgSend</c> with an object argument and no result.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="argument">The argument.</param>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial void SendVoid(nint receiver, nint selector, nint argument);

    /// <summary>Native <c>CFDataCreate</c>.</summary>
    /// <param name="allocator">The allocator, or 0 for the default.</param>
    /// <param name="bytes">The bytes to copy.</param>
    /// <param name="length">The number of bytes.</param>
    /// <returns>The data object.</returns>
    [LibraryImport(CoreFoundation, EntryPoint = "CFDataCreate")]
    internal static partial nint DataCreate(nint allocator, byte* bytes, nint length);

    /// <summary>Native <c>CFRelease</c>.</summary>
    /// <param name="value">The object.</param>
    [LibraryImport(CoreFoundation, EntryPoint = "CFRelease")]
    internal static partial void Release(nint value);

    /// <summary>Native <c>CGDataProviderCreateWithCFData</c>.</summary>
    /// <param name="data">The data object.</param>
    /// <returns>The data provider.</returns>
    [LibraryImport(CoreGraphics, EntryPoint = "CGDataProviderCreateWithCFData")]
    internal static partial nint DataProviderCreate(nint data);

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
        double* decode,
        byte shouldInterpolate,
        int intent);
}
