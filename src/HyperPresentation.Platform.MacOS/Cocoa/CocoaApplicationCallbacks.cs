// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>The functions AppKit calls as the methods of the application delegate class.</summary>
/// <remarks>
/// Part of the native layer: it is internal because AppKit reaches the methods only through raw function pointers. An exception that
/// escaped one would end the process, so each catches what the app's subscribers throw.
/// </remarks>
[SupportedOSPlatform("macos26.0")]
internal static unsafe class CocoaApplicationCallbacks
{
    /// <summary>The type encoding of <c>applicationShouldTerminate:</c>: it takes the application and returns an unsigned integer.</summary>
    private const string ShouldTerminateTypes = "Q@:@";

    /// <summary>The type encoding of <c>application:openURLs:</c>: it takes the application and an array and returns nothing.</summary>
    private const string OpenUrlsTypes = "v@:@@";

    /// <summary>Gets the methods to add to the delegate class.</summary>
    /// <returns>The methods.</returns>
    internal static ObjectiveCMethod[] Methods() =>
    [
        new(CocoaSelectors.ApplicationShouldTerminate, (nint)(delegate* unmanaged<nint, nint, nint, nuint>)&ShouldTerminate, ShouldTerminateTypes),
        new(CocoaSelectors.ApplicationOpenUrls, (nint)(delegate* unmanaged<nint, nint, nint, nint, void>)&OpenUrls, OpenUrlsTypes),
    ];

    /// <summary>The body of <c>applicationShouldTerminate:</c>.</summary>
    /// <param name="self">The delegate object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="application">The application.</param>
    /// <returns>Whether the application may end: cancel, now or later.</returns>
    [UnmanagedCallersOnly]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static nuint ShouldTerminate(nint self, nint selector, nint application)
    {
        try
        {
            return CocoaApplicationDelegate.OwnerOf(new(self))?.ShouldTerminate() ?? CocoaTermination.Now;
        }
        catch (Exception failure) when (failure is not (OutOfMemoryException or AccessViolationException))
        {
            // Ending is the safe answer to a failure: staying would leave a person unable to quit or to log out.
            Trace.TraceError("Quitting failed: {0}", failure);
            return CocoaTermination.Now;
        }
    }

    /// <summary>The body of <c>application:openURLs:</c>.</summary>
    /// <param name="self">The delegate object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="application">The application.</param>
    /// <param name="urls">The <c>NSArray</c> of <c>NSURL</c> to open.</param>
    [UnmanagedCallersOnly]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void OpenUrls(nint self, nint selector, nint application, nint urls)
    {
        try
        {
            CocoaApplicationDelegate.OwnerOf(new(self))?.OpenUrls(new(urls));
        }
        catch (Exception failure) when (failure is not (OutOfMemoryException or AccessViolationException))
        {
            Trace.TraceError("Opening files failed: {0}", failure);
        }
    }
}
