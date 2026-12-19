// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>Registers the class that follows the system's notices.</summary>
internal static class SystemObserverClass
{
    /// <summary>Finds the monitor of an observer object.</summary>
    /// <param name="observer">The object AppKit called.</param>
    /// <returns>The monitor, or <see langword="null"/> once the observer is disposed.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static CocoaSystemMonitor? MonitorOf(ObjectiveCObject observer) => ClassOf().Owner.OwnerOf(observer) as CocoaSystemMonitor;

    /// <summary>Finds the observer class, or makes it the first time.</summary>
    /// <returns>The class.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static ObjectiveCOwnedClass ClassOf() =>
        ObjectiveCOwnedClasses.Define(CocoaFrameworks.Class("NSObject"u8), CocoaSystemObserver.ClassName, CocoaSystemCallbacks.Methods());
}
