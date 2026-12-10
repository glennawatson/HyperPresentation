// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using AppKit;
using Foundation;

namespace HyperPresentation.CocoaWindowRun;

/// <summary>
/// Ends a modal session on the main thread, as a click would: OK on the open panel, or an abort. It derives from
/// <see cref="NSObject"/> because the macOS bindings only let an <see cref="NSObject"/> subclass export a method that another thread
/// can ask the main thread to run.
/// </summary>
/// <param name="pressOk">Whether to press the panel's OK button instead of aborting.</param>
[Register("HyperPresentationModalEnder")]
internal sealed class ModalEnder(bool pressOk) : NSObject
{
    /// <summary>The selector of <see cref="End"/>.</summary>
    internal const string EndSelector = "end";

    /// <summary>Ends the session. Runs on the main thread.</summary>
    [Export(EndSelector)]
    internal void End()
    {
        var application = NSApplication.SharedApplication;
        if (pressOk && application.ModalWindow is { } panel)
        {
            _ = application.SendAction(new("ok:"), panel, this);
            return;
        }

        application.AbortModal();
    }
}
