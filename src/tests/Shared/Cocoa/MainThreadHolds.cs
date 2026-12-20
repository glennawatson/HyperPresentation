// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.MacOS.Cocoa;
using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Testing.Cocoa;

/// <summary>
/// Takes and gives back holds on AppKit objects, giving them back on the main thread. The last hold on a menu takes the menu apart, and
/// AppKit ends the process when that happens on the finalizer's thread while the main thread changes another menu.
/// </summary>
internal sealed class MainThreadHolds : IObjectiveCHolds
{
    /// <summary>The runtime's retain and release.</summary>
    private readonly ObjectiveCRuntimeHolds _runtime = new();

    /// <inheritdoc/>
    public void Retain(nint handle) => _runtime.Retain(handle);

    /// <inheritdoc/>
    public void Release(nint handle)
    {
        if (ObjectiveCMessages.SendBoolean(CocoaFrameworks.Class("NSThread"u8).AsObject, CocoaSelectors.IsMainThread))
        {
            _runtime.Release(handle);
            return;
        }

        MainQueue.Post(() => _runtime.Release(handle));
    }
}
