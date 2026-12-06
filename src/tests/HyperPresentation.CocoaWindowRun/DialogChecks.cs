// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Platform.MacOS.Cocoa;
using HyperPresentation.Windowing.Windows;
using EventNativeMethods = HyperPresentation.CocoaWindowRun.Events.NativeMethods;

namespace HyperPresentation.CocoaWindowRun;

/// <summary>
/// Shows alerts and file panels, which run their own modal loop and wait for a person. A timer on another thread ends each modal
/// session as a click would, by asking the main thread to press a button or to abort the session.
/// </summary>
[SupportedOSPlatform("macos")]
internal static class DialogChecks
{
    /// <summary>The wait before a modal session is ended, in milliseconds.</summary>
    private const int EndAfterMilliseconds = 700;

    /// <summary>The wait before a modal session that is still open is aborted, in milliseconds.</summary>
    private const int AbortAfterMilliseconds = 5000;

    /// <summary>The heading of every alert.</summary>
    private const string AlertTitle = "Title";

    /// <summary>The message of every alert.</summary>
    private const string AlertMessage = "Message";

    /// <summary>How a modal session is ended.</summary>
    private enum Ending
    {
        /// <summary>The session is aborted, as a close does.</summary>
        Abort = 0,

        /// <summary>The panel's OK button is pressed.</summary>
        PanelOk = 2,
    }

    /// <summary>Runs every dialog step.</summary>
    /// <param name="report">Receives one line for each step.</param>
    /// <returns><see langword="true"/> when every step worked.</returns>
    internal static bool Run(TextWriter report)
    {
        // The frameworks must be loaded and the application made before an alert exists.
        _ = NativeMethods.Send(NativeMethods.GetClass("NSApplication"), Selectors.SharedApplication);
        var worked = CheckReport.Step(report, "alerts", string.Empty, static _ => Alerts());
        worked &= CheckReport.Step(report, "open panels", Path.GetTempPath(), OpenPanels);
        worked &= CheckReport.Step(report, "save panels", Path.GetTempPath(), SavePanels);
        return worked;
    }

    /// <summary>Shows an alert and ends it after a moment.</summary>
    /// <param name="request">The message.</param>
    /// <param name="ending">How the session ends.</param>
    /// <returns>The answer.</returns>
    private static MessageResult Alert(MessageRequest request, Ending ending)
    {
        using var timers = EndModalLater(ending);
        return CocoaAlert.Show(request);
    }

    /// <summary>Shows a panel and ends it after a moment.</summary>
    /// <param name="request">The selection requested.</param>
    /// <param name="ending">How the session ends.</param>
    /// <returns>The chosen paths.</returns>
    private static string[] Panel(FilePickerRequest request, Ending ending)
    {
        using var timers = EndModalLater(ending);
        return CocoaFilePanel.Choose(request);
    }

    /// <summary>Starts the timers that end the modal session: the ending asked for, and an abort in case that one did nothing.</summary>
    /// <param name="ending">How the session ends.</param>
    /// <returns>The timers, which the caller disposes when the session is over.</returns>
    private static EndTimers EndModalLater(Ending ending)
    {
        var application = NativeMethods.Send(NativeMethods.GetClass("NSApplication"), Selectors.SharedApplication);
        var modes = NativeMethods.Send(NativeMethods.GetClass("NSMutableArray"), Selectors.Array);
        NativeMethods.SendVoid(modes, Selectors.AddObject, Cocoa.Text("NSModalPanelRunLoopMode"));
        NativeMethods.SendVoid(modes, Selectors.AddObject, Cocoa.Text("kCFRunLoopCommonModes"));
        _ = NativeMethods.Send(modes, NativeMethods.Selector("retain"));
        EndRequest asked = new(application, modes, ending);
        EndRequest backstop = new(application, modes, Ending.Abort);
        return new(
            new(static state => ((EndRequest)state!).Send(), asked, EndAfterMilliseconds, Timeout.Infinite),
            new(static state => ((EndRequest)state!).Send(), backstop, AbortAfterMilliseconds, Timeout.Infinite));
    }

    /// <summary>
    /// Shows alerts of every kind and with every set of buttons, each closed without a choice, as a close does. Pressing a button from
    /// another thread is not reliable on headless runners; which button gives which answer is covered by the CocoaAlert tests.
    /// </summary>
    /// <returns><see langword="true"/> when each gave the answer a dismissed alert stands for.</returns>
    private static bool Alerts() =>
        Alert(new(AlertTitle, AlertMessage, MessageKind.Information, MessageButtons.Ok), Ending.Abort) == MessageResult.Ok
        && Alert(new(AlertTitle, AlertMessage, MessageKind.Error, MessageButtons.OkCancel), Ending.Abort) == MessageResult.Cancel
        && Alert(new(AlertTitle, AlertMessage, MessageKind.Question, MessageButtons.YesNo), Ending.Abort) == MessageResult.No
        && Alert(new(AlertTitle, AlertMessage, MessageKind.Warning, MessageButtons.YesNoCancel), Ending.Abort) == MessageResult.Cancel;

    /// <summary>Shows open panels for files and for folders, with filters that limit the files and filters that do not.</summary>
    /// <param name="folder">A folder to open in.</param>
    /// <returns><see langword="true"/> when no panel chose a path, as none was asked to.</returns>
    private static bool OpenPanels(string folder)
    {
        FileFilter[] limited = [new("Documents", ["*.pdf", "*.txt"])];
        FileFilter[] open = [new("Anything", ["*"])];
        var files = Panel(new(folder, null, true, false, "Open files") { Filters = limited }, Ending.PanelOk);
        var folders = Panel(new(folder, null, false, true, "Open folder") { Filters = open }, Ending.Abort);
        var anything = Panel(new(folder, null, false, false, "Open any") { Filters = open }, Ending.Abort);
        return files.Length == 0 && folders.Length == 0 && anything.Length == 0;
    }

    /// <summary>Shows save panels, one aborted and one ended with OK, which may or may not give a path.</summary>
    /// <param name="folder">A folder to open in.</param>
    /// <returns><see langword="true"/> when the aborted panel chose nothing.</returns>
    private static bool SavePanels(string folder)
    {
        var cancelled = Panel(new(folder, "report.txt", false, false, "Save"), Ending.Abort);
        _ = Panel(new(folder, "report.txt", false, false, "Save") { Filters = [new("Text", ["*.txt"])] }, Ending.PanelOk);
        return cancelled.Length == 0;
    }

    /// <summary>One request to end a modal session, made from a timer's thread.</summary>
    /// <param name="application">The application object.</param>
    /// <param name="modes">The run loop modes the call is made in.</param>
    /// <param name="ending">How the session ends.</param>
    private sealed class EndRequest(nint application, nint modes, Ending ending)
    {
        /// <summary>Asks the main thread to end the session. The call is made from the timer's thread, which is what the main thread's run loop is for.</summary>
        internal void Send()
        {
            var receiver = ending is Ending.PanelOk ? NativeMethods.Send(application, NativeMethods.Selector("modalWindow")) : application;
            var action = ending is Ending.PanelOk ? "ok:" : "abortModal";
            EventNativeMethods.SendOnMainThread(
                receiver,
                NativeMethods.Selector("performSelectorOnMainThread:withObject:waitUntilDone:modes:"),
                NativeMethods.Selector(action),
                0,
                0,
                modes);
        }
    }

    /// <summary>The two timers of one modal session.</summary>
    /// <param name="first">The timer that ends the session as asked.</param>
    /// <param name="backstop">The timer that aborts a session still open.</param>
    private sealed class EndTimers(Timer first, Timer backstop) : IDisposable
    {
        /// <inheritdoc/>
        public void Dispose()
        {
            first.Dispose();
            backstop.Dispose();
        }
    }
}
