// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>The function AppKit calls as the <c>NSDraggingSource</c> method of the drag source class.</summary>
/// <remarks>
/// Part of the native layer, unsafe because an <c>UnmanagedCallersOnly</c> method is reached only through <c>&amp;Method</c>.
/// <see cref="CocoaFileDrag"/> is the public type above it.
/// </remarks>
[SupportedOSPlatform("macos26.0")]
internal static unsafe class CocoaDragCallbacks
{
    /// <summary>The <c>NSDragOperationCopy</c> operation.</summary>
    private const nuint CopyOperation = 1;

    /// <summary>Gets the methods to add to the drag source class.</summary>
    /// <returns>The methods.</returns>
    internal static ObjectiveCMethod[] Methods() =>
    [
        new(CocoaSelectors.SourceOperationMask, (nint)(delegate* unmanaged<nint, nint, nint, nint, nuint>)&OperationMask, "Q@:@q"),
    ];

    /// <summary>The body of <c>draggingSession:sourceOperationMaskForDraggingContext:</c>: the files are only copied.</summary>
    /// <param name="source">The source object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="session">The session.</param>
    /// <param name="context">Whether the drag is inside or outside the application.</param>
    /// <returns>The copy operation.</returns>
    [UnmanagedCallersOnly]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static nuint OperationMask(nint source, nint selector, nint session, nint context) => CopyOperation;
}
