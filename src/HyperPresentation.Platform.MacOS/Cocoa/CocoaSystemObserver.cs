// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.Versioning;
using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>
/// The Objective-C object that receives the system's notifications for a <see cref="CocoaSystemMonitor"/>. It is an instance of
/// <c>HyperPresentationSystemObserver</c>, a class derived from <c>NSObject</c> at run time. The application's delegate calls
/// belong to <see cref="CocoaApplicationDelegate"/>.
/// </summary>
/// <remarks>
/// Sources: NSWorkspaceWillSleepNotification, NSWorkspaceDidWakeNotification, NSWorkspaceWillPowerOffNotification,
/// NSWorkspaceAccessibilityDisplayOptionsDidChangeNotification, NSApplicationDidChangeScreenParametersNotification,
/// NSCurrentLocaleDidChangeNotification and NSProcessInfoPowerStateDidChangeNotification.
/// </remarks>
[DebuggerDisplay("CocoaSystemObserver: {Object}")]
[SupportedOSPlatform("macos26.0")]
internal sealed class CocoaSystemObserver : IDisposable
{
    /// <summary>The class, made the first time an observer is.</summary>
    private readonly ObjectiveCOwnedClass _class;

    /// <summary>The observer object, which this owns.</summary>
    private readonly ObjectiveCReference _observer;

    /// <summary>The workspace's notification center.</summary>
    private readonly ObjectiveCObject _workspaceCenter;

    /// <summary>The process's notification center.</summary>
    private readonly ObjectiveCObject _center;

    /// <summary>Initializes a new instance of the <see cref="CocoaSystemObserver"/> class and starts observing.</summary>
    /// <param name="holds">Gives the object back.</param>
    /// <param name="monitor">What is told of each call.</param>
    /// <exception cref="InvalidOperationException">The runtime made no object.</exception>
    internal CocoaSystemObserver(IObjectiveCHolds holds, CocoaSystemMonitor monitor)
    {
        _class = ClassOf();
        var made = ObjectiveCMessages.Send(ObjectiveCMessages.Send(_class.Class.AsObject, CocoaSelectors.Alloc), CocoaSelectors.Init);
        _observer = ObjectiveCReference.Adopt(holds, made.ToPointer()) ?? throw new InvalidOperationException("The system observer class made no object.");
        _class.Owner.Attach(_observer.Object, monitor);

        var workspace = ObjectiveCMessages.Send(CocoaFrameworks.Class("NSWorkspace"u8).AsObject, CocoaSelectors.SharedWorkspace);
        _workspaceCenter = ObjectiveCMessages.Send(workspace, CocoaSelectors.NotificationCenter);
        _center = ObjectiveCMessages.Send(CocoaFrameworks.Class("NSNotificationCenter"u8).AsObject, CocoaSelectors.DefaultCenter);

        Observe(_workspaceCenter, CocoaSelectors.SystemWillSleep, CocoaFrameworks.AppKitConstant("NSWorkspaceWillSleepNotification"));
        Observe(_workspaceCenter, CocoaSelectors.SystemDidWake, CocoaFrameworks.AppKitConstant("NSWorkspaceDidWakeNotification"));
        Observe(_workspaceCenter, CocoaSelectors.SystemWillPowerOff, CocoaFrameworks.AppKitConstant("NSWorkspaceWillPowerOffNotification"));
        Observe(_workspaceCenter, CocoaSelectors.PreferencesChanged, CocoaFrameworks.AppKitConstant("NSWorkspaceAccessibilityDisplayOptionsDidChangeNotification"));
        Observe(_center, CocoaSelectors.ScreensChanged, CocoaFrameworks.AppKitConstant("NSApplicationDidChangeScreenParametersNotification"));
        Observe(_center, CocoaSelectors.PreferencesChanged, CocoaFrameworks.FoundationConstant("NSCurrentLocaleDidChangeNotification"));
        Observe(_center, CocoaSelectors.PreferencesChanged, CocoaFrameworks.FoundationConstant("NSProcessInfoPowerStateDidChangeNotification"));
    }

    /// <summary>Gets the observer object.</summary>
    internal ObjectiveCObject Object => _observer.Object;

    /// <summary>Gets the name of the observer class.</summary>
    private static ReadOnlySpan<byte> ClassName => "HyperPresentationSystemObserver"u8;

    /// <inheritdoc/>
    public void Dispose()
    {
        ObjectiveCMessages.SendVoid(_workspaceCenter, CocoaSelectors.RemoveObserver, _observer.Object);
        ObjectiveCMessages.SendVoid(_center, CocoaSelectors.RemoveObserver, _observer.Object);
        _class.Owner.Detach(_observer.Object);
        _observer.Dispose();
    }

    /// <summary>Finds the monitor of an observer object.</summary>
    /// <param name="observer">The object AppKit called.</param>
    /// <returns>The monitor, or <see langword="null"/> once the observer is disposed.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static CocoaSystemMonitor? MonitorOf(ObjectiveCObject observer) => ClassOf().Owner.OwnerOf(observer) as CocoaSystemMonitor;

    /// <summary>Finds the observer class, or makes it the first time.</summary>
    /// <returns>The class.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ObjectiveCOwnedClass ClassOf() =>
        ObjectiveCOwnedClasses.Define(CocoaFrameworks.Class("NSObject"u8), ClassName, CocoaSystemCallbacks.Methods());

    /// <summary>Asks a notification center to call a method for a notification.</summary>
    /// <param name="center">The center.</param>
    /// <param name="action">The method.</param>
    /// <param name="notification">The notification's name.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void Observe(ObjectiveCObject center, ObjectiveCSelector action, ObjectiveCObject notification) =>
        NativeMethods.SendVoidObserver(
            center.ToPointer(),
            CocoaSelectors.AddObserver.ToPointer(),
            _observer.Object.ToPointer(),
            action.ToPointer(),
            notification.ToPointer(),
            0);
}
