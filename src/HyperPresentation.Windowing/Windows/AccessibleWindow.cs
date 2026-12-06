// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Windowing.Accessibility;

namespace HyperPresentation.Windowing.Windows;

/// <summary>A native window and the bridge that publishes it to the system's screen readers, opened and closed together.</summary>
[DebuggerDisplay("AccessibleWindow: {Window}")]
public sealed class AccessibleWindow : IDisposable
{
    /// <summary>Initializes a new instance of the <see cref="AccessibleWindow"/> class.</summary>
    /// <param name="window">The window, which this instance now owns.</param>
    /// <param name="accessibility">The bridge the window publishes through, which this instance now owns.</param>
    public AccessibleWindow(IPlatformWindow window, IAccessibilityBridge accessibility)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(accessibility);
        Window = window;
        Accessibility = accessibility;
    }

    /// <summary>Gets the window.</summary>
    public IPlatformWindow Window { get; }

    /// <summary>Gets the bridge that publishes the window to the system's screen readers.</summary>
    public IAccessibilityBridge Accessibility { get; }

    /// <summary>Closes the window, then stops the bridge it published through.</summary>
    public void Dispose()
    {
        // The window unpublishes its tree through the bridge as it closes, so the bridge must outlive it.
        Window.Dispose();
        Accessibility.Dispose();
    }
}
