// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using HyperPresentation.Rendering.Metal.ObjectiveC;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>The functions AppKit calls as the methods of the system observer class.</summary>
/// <remarks>
/// Part of the native layer: it is internal because AppKit reaches the methods only through raw function pointers. An exception that
/// escaped one would end the process, so each catches what the app's subscribers throw. A notification center delivers on the thread
/// that posted, which for some of these is not the main thread, so each call that arrives elsewhere is passed to the main thread, where the
/// monitor is used.
/// </remarks>
[SupportedOSPlatform("macos26.0")]
internal static unsafe class CocoaSystemCallbacks
{
    /// <summary>The type encoding of a method that takes one object and returns nothing.</summary>
    private const string TakesObject = "v@:@";

    /// <summary>Gets the methods to add to the observer class.</summary>
    /// <returns>The methods.</returns>
    internal static ObjectiveCMethod[] Methods() =>
    [
        new(CocoaSelectors.SystemWillSleep, (nint)(delegate* unmanaged<nint, nint, nint, void>)&WillSleep, TakesObject),
        new(CocoaSelectors.SystemDidWake, (nint)(delegate* unmanaged<nint, nint, nint, void>)&DidWake, TakesObject),
        new(CocoaSelectors.SystemWillPowerOff, (nint)(delegate* unmanaged<nint, nint, nint, void>)&WillPowerOff, TakesObject),
        new(CocoaSelectors.ScreensChanged, (nint)(delegate* unmanaged<nint, nint, nint, void>)&ScreensChanged, TakesObject),
        new(CocoaSelectors.PreferencesChanged, (nint)(delegate* unmanaged<nint, nint, nint, void>)&PreferencesChanged, TakesObject),
    ];

    /// <summary>The body of the sleep notification.</summary>
    /// <param name="observer">The observer object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="notification">The notification.</param>
    [UnmanagedCallersOnly]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void WillSleep(nint observer, nint selector, nint notification) =>
        Run(observer, selector, notification, static monitor => monitor.Raise(SystemNoticeKind.Suspending));

    /// <summary>The body of the wake notification.</summary>
    /// <param name="observer">The observer object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="notification">The notification.</param>
    [UnmanagedCallersOnly]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void DidWake(nint observer, nint selector, nint notification) =>
        Run(observer, selector, notification, static monitor => monitor.Raise(SystemNoticeKind.Resumed));

    /// <summary>The body of the power off notification, which cannot be refused.</summary>
    /// <param name="observer">The observer object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="notification">The notification.</param>
    [UnmanagedCallersOnly]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void WillPowerOff(nint observer, nint selector, nint notification) =>
        Run(observer, selector, notification, static monitor => monitor.Raise(SystemNoticeKind.SessionEnding));

    /// <summary>The body of the screen parameters notification.</summary>
    /// <param name="observer">The observer object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="notification">The notification.</param>
    [UnmanagedCallersOnly]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void ScreensChanged(nint observer, nint selector, nint notification) =>
        Run(observer, selector, notification, static monitor => monitor.DisplaysChanged());

    /// <summary>The body of the notifications of changed preferences, which include the power mode.</summary>
    /// <param name="observer">The observer object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="notification">The notification.</param>
    [UnmanagedCallersOnly]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void PreferencesChanged(nint observer, nint selector, nint notification) =>
        Run(observer, selector, notification, static monitor => monitor.Refresh());

    /// <summary>Makes one of AppKit's calls on the monitor on the main thread, keeping an exception below AppKit's frames.</summary>
    /// <param name="observer">The object AppKit called.</param>
    /// <param name="selector">The method AppKit called.</param>
    /// <param name="notification">The notification AppKit passed.</param>
    /// <param name="call">What to do.</param>
    private static void Run(nint observer, nint selector, nint notification, Action<CocoaSystemMonitor> call)
    {
        if (!ObjectiveCMessages.SendBoolean(CocoaFrameworks.Class("NSThread"u8).AsObject, CocoaSelectors.IsMainThread))
        {
            // Source: NSObject performSelectorOnMainThread:withObject:waitUntilDone:, which holds the observer and the notification until the call.
            NativeMethods.SendVoidOnMainThread(observer, CocoaSelectors.PerformOnMainThread.ToPointer(), selector, notification, 0);
            return;
        }

        if (SystemObserverClass.MonitorOf(new(observer)) is not { } monitor)
        {
            return;
        }

        try
        {
            call(monitor);
        }
        catch (Exception failure) when (failure is not (OutOfMemoryException or AccessViolationException))
        {
            Trace.TraceError("A system notice failed: {0}", failure);
        }
    }
}
