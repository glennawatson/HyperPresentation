// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if APPKIT_TEST_HOST
using AppKit;
using Foundation;

namespace HyperPresentation.Platform.MacOS.Tests;

/// <summary>
/// Starts the tests once AppKit has launched the test app. It derives from <see cref="NSApplicationDelegate"/> because the macOS
/// bindings receive the launch only through a delegate subclass.
/// </summary>
[Register(nameof(MacTestAppDelegate))]
internal sealed class MacTestAppDelegate : NSApplicationDelegate
{
    /// <inheritdoc/>
    public override void DidFinishLaunching(NSNotification notification)
    {
        // AppKit waits for this method, so the tests run on the thread pool and exit the process when they finish.
        _ = Task.Run(MacTestRunner.RunAsync);
    }

    /// <summary>Starts AppKit with this delegate and runs its loop until the tests exit the process.</summary>
    internal static void RunApplication()
    {
        // The .NET 10 bindings take this thread as AppKit's main thread here, and refuse every AppKit call until then. The .NET 11
        // bindings find the main thread themselves, and this call does nothing.
        NSApplication.Init();
        var application = NSApplication.SharedApplication;
        application.Delegate = new MacTestAppDelegate();
        application.Run();
    }
}
#endif
