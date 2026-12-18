// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.Versioning;
using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>
/// Sends the AppKit messages whose results are Core Graphics structures. A Mac is Apple silicon, where a <c>CGRect</c> of four doubles
/// comes back in floating point registers through <c>objc_msgSend</c>.
/// </summary>
[SupportedOSPlatform("macos26.0")]
public static class CocoaMessages
{
    /// <summary>Sends a message with no arguments that returns a <c>CGRect</c>, such as <c>frame</c> or <c>bounds</c>.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <returns>The rectangle.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static CoreGraphicsRect SendRect(ObjectiveCObject receiver, ObjectiveCSelector selector) =>
        NativeMethods.SendRect(receiver.ToPointer(), selector.ToPointer());

    /// <summary>Sends a message with a <c>CGRect</c> that returns a <c>CGRect</c>, such as <c>contentRectForFrameRect:</c>.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="rect">The rectangle passed.</param>
    /// <returns>The rectangle returned.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static CoreGraphicsRect SendRect(ObjectiveCObject receiver, ObjectiveCSelector selector, CoreGraphicsRect rect) =>
        NativeMethods.SendRect(receiver.ToPointer(), selector.ToPointer(), rect);

    /// <summary>Sends a message with no arguments that returns a <c>CGPoint</c>, which comes back in registers.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <returns>The point.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static CoreGraphicsPoint SendPoint(ObjectiveCObject receiver, ObjectiveCSelector selector) =>
        NativeMethods.SendPoint(receiver.ToPointer(), selector.ToPointer());

    /// <summary>Sends a message with no arguments that returns an <c>unsigned short</c>, such as <c>keyCode</c>.</summary>
    /// <param name="receiver">The object.</param>
    /// <param name="selector">The selector.</param>
    /// <returns>The value.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort SendShort(ObjectiveCObject receiver, ObjectiveCSelector selector) =>
        NativeMethods.SendShort(receiver.ToPointer(), selector.ToPointer());
}
