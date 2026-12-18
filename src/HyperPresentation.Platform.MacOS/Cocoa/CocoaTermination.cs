// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>
/// Decides how the application answers <c>applicationShouldTerminate:</c>, which the Quit menu item, the Dock's Quit and log out reach, and
/// answers it later with <c>replyToApplicationShouldTerminate:</c> when the windows take time to close. It touches no AppKit object, so
/// the decision is tested without a Mac.
/// </summary>
/// <remarks>
/// Source: NSApplicationDelegate applicationShouldTerminate:, NSApplication.TerminateReply and
/// NSApplication replyToApplicationShouldTerminate:. Returning <see cref="Later"/> makes AppKit run its loop until the reply comes, which
/// is for delegates that need to ask about unsaved work before they decide to quit.
/// </remarks>
[DebuggerDisplay("CocoaTermination: pending {Pending}")]
internal sealed class CocoaTermination
{
    /// <summary>The NSTerminateCancel reply: the application stays running.</summary>
    internal const nuint Cancel = 0;

    /// <summary>The NSTerminateNow reply: the application ends.</summary>
    internal const nuint Now = 1;

    /// <summary>The NSTerminateLater reply: the application ends when it replies.</summary>
    internal const nuint Later = 2;

    /// <summary>Sends the late reply to AppKit.</summary>
    private readonly Action<bool> _reply;

    /// <summary>Initializes a new instance of the <see cref="CocoaTermination"/> class.</summary>
    /// <param name="reply">Sends <c>replyToApplicationShouldTerminate:</c> to AppKit.</param>
    internal CocoaTermination(Action<bool> reply)
    {
        ArgumentNullException.ThrowIfNull(reply);
        _reply = reply;
    }

    /// <summary>Gets a value indicating whether AppKit waits for a reply.</summary>
    internal bool Pending { get; private set; }

    /// <summary>Answers a request to end the application, once the windows were asked to close the way a person closes them.</summary>
    /// <param name="refused">Whether the app asked the session not to end.</param>
    /// <param name="windowsOpen">How many windows are still open after the close requests.</param>
    /// <returns>The reply to give AppKit now.</returns>
    internal nuint Begin(bool refused, int windowsOpen)
    {
        if (refused)
        {
            return Cancel;
        }

        if (windowsOpen <= 0)
        {
            return Now;
        }

        Pending = true;
        return Later;
    }

    /// <summary>Tells a window was closed, which ends the wait once the last one is.</summary>
    /// <param name="windowsOpen">How many windows are open now.</param>
    internal void WindowClosed(int windowsOpen)
    {
        if (!Pending || windowsOpen > 0)
        {
            return;
        }

        Pending = false;
        _reply(true);
    }

    /// <summary>Gives up a wait that is not over, because the app decided to stay.</summary>
    internal void Refuse()
    {
        if (!Pending)
        {
            return;
        }

        Pending = false;
        _reply(false);
    }
}
