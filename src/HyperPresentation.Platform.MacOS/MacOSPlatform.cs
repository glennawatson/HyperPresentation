// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using HyperPresentation.Platform.MacOS.Cocoa;
using HyperPresentation.Windowing;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Platform.MacOS;

/// <summary>
/// Opens an app's window on macOS, published to screen readers through NSAccessibility. The window calls AppKit through typed
/// Objective-C messages, so it needs no macOS workload. AppKit answers only on the process's main thread, so open and pump the window
/// there.
/// </summary>
[SupportedOSPlatform("macos26.0")]
public static class MacOSPlatform
{
    /// <summary>The reason a process that is not arm64 gets no window.</summary>
    private const string NeedsArm64 = "A macOS window needs an arm64 process: Intel Macs and Rosetta are not supported.";

    /// <summary>Opens a Cocoa window on the main thread, drawn by the render backend the app chose unless the environment overrides it.</summary>
    /// <param name="preference">The render backend the app's settings ask for.</param>
    /// <returns>The window and its accessibility bridge, owned by the caller.</returns>
    /// <exception cref="PlatformNotSupportedException">The process is not arm64, so the window's Objective-C calls would be wrong.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static AccessibleWindow Open(RenderBackendPreference preference) =>
        RuntimeInformation.ProcessArchitecture == Architecture.Arm64
            ? DisposeOnFailure.Make(
                new MacAccessibilityBridge(),
                RenderBackendChoices.Choose(preference),
                static (accessibility, chosen) => new AccessibleWindow(new CocoaWindow(chosen, accessibility), accessibility))
            : throw new PlatformNotSupportedException(NeedsArm64);

    /// <summary>
    /// Gets the files and links macOS asks the app to open: from Finder, the Dock icon, the <c>open</c> command and other apps. Each batch
    /// holds the path of each file and the text of each link, as launch arguments do, so <c>Activation.Parse</c> reads them. A batch that
    /// arrived before the first subscriber is given to it. The app's Info.plist must declare the document and link types, which
    /// <c>HyperPresentation.Icons.Baking</c> writes from the app description.
    /// </summary>
    /// <returns>The batches, which come on the main thread. It tells nothing when the app set a delegate of its own.</returns>
    /// <exception cref="PlatformNotSupportedException">The process is not arm64.</exception>
    public static IObservable<string[]> OpenedItems() =>
        RuntimeInformation.ProcessArchitecture == Architecture.Arm64
            ? (IObservable<string[]>?)CocoaApplicationDelegate.Shared()?.Opened ?? new Signal<string[]>()
            : throw new PlatformNotSupportedException(NeedsArm64);

    /// <summary>
    /// Answers a request to quit that is waiting with a refusal. A quit from the Dock, the Quit menu item or log out asks every window to
    /// close the way a person closes it, and waits until they have; call this when the app decided to stay open, such as when a person
    /// cancelled the question about unsaved work. It does nothing when no quit waits.
    /// </summary>
    /// <exception cref="PlatformNotSupportedException">The process is not arm64.</exception>
    public static void StayRunning()
    {
        if (RuntimeInformation.ProcessArchitecture != Architecture.Arm64)
        {
            throw new PlatformNotSupportedException(NeedsArm64);
        }

        CocoaApplicationDelegate.Shared()?.StayRunning();
    }
}
