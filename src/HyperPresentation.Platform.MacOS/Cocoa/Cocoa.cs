// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Text;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>Small Cocoa helpers the window and the accessibility bridge share: strings and rectangles that come back differently on Intel and Apple silicon.</summary>
internal static unsafe class Cocoa
{
    /// <summary>The longest text turned into an NSString on the stack.</summary>
    private const int StackTextBytes = 512;

    /// <summary>Makes an autoreleased NSString from text.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The string.</returns>
    internal static nint Text(string text)
    {
        var length = Encoding.UTF8.GetMaxByteCount(text.Length) + 1;
        var bytes = length <= StackTextBytes ? stackalloc byte[StackTextBytes] : new byte[length];
        var written = Encoding.UTF8.GetBytes(text, bytes);
        bytes[written] = 0;
        fixed (byte* pointer = bytes)
        {
            return NativeMethods.SendText(NativeMethods.GetClass("NSString"), Selectors.StringWithUtf8, pointer);
        }
    }

    /// <summary>Asks an object for a rectangle.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector of a method that returns a rectangle.</param>
    /// <returns>The rectangle.</returns>
    /// <remarks>
    /// Excluded from coverage: the Intel arm of the choice runs only on an Intel Mac, and the CI macOS runners are Apple silicon. The
    /// method holds nothing but the choice of entry point.
    /// </remarks>
    [ExcludeFromCodeCoverage]
    internal static CocoaRect Rect(nint receiver, nint selector) =>
        RuntimeInformation.ProcessArchitecture == Architecture.Arm64 ? NativeMethods.SendRect(receiver, selector) : RectIntel(receiver, selector);

    /// <summary>Asks an object to turn one rectangle into another.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector of a method that takes and returns a rectangle.</param>
    /// <param name="argument">The rectangle argument.</param>
    /// <returns>The rectangle.</returns>
    /// <remarks>Excluded from coverage for the reason <see cref="Rect(nint, nint)"/> is.</remarks>
    [ExcludeFromCodeCoverage]
    internal static CocoaRect Rect(nint receiver, nint selector, in CocoaRect argument) =>
        RuntimeInformation.ProcessArchitecture == Architecture.Arm64
            ? NativeMethods.SendRectFromRect(receiver, selector, argument)
            : RectFromRectIntel(receiver, selector, argument);

    /// <summary>Asks an object for a rectangle on an Intel Mac, which returns a structure this large through memory the caller passes.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector of a method that returns a rectangle.</param>
    /// <returns>The rectangle.</returns>
    /// <remarks>Excluded from coverage: it runs only on an Intel Mac, and the CI macOS runners are Apple silicon.</remarks>
    [ExcludeFromCodeCoverage]
    private static CocoaRect RectIntel(nint receiver, nint selector)
    {
        CocoaRect rect;
        NativeMethods.SendRectIntel(&rect, receiver, selector);
        return rect;
    }

    /// <summary>Asks an object to turn one rectangle into another on an Intel Mac.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector of a method that takes and returns a rectangle.</param>
    /// <param name="argument">The rectangle argument.</param>
    /// <returns>The rectangle.</returns>
    /// <remarks>Excluded from coverage: it runs only on an Intel Mac, and the CI macOS runners are Apple silicon.</remarks>
    [ExcludeFromCodeCoverage]
    private static CocoaRect RectFromRectIntel(nint receiver, nint selector, in CocoaRect argument)
    {
        CocoaRect rect;
        NativeMethods.SendRectFromRectIntel(&rect, receiver, selector, argument);
        return rect;
    }
}
