// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Answers the modal dialog a window opens, from another thread, the way a person would: it waits for the dialog to appear over the window and
/// then sends it a button press or some typed text. If no dialog shows in time it ends the dialog thread's message loop so a test cannot hang.
/// </summary>
[SupportedOSPlatform("windows")]
internal static class Win32DialogDriver
{
    /// <summary>The WM_COMMAND message, which a button press sends to its dialog.</summary>
    internal const uint CommandMessage = 0x0111;

    /// <summary>The BM_CLICK message, which presses a button.</summary>
    internal const uint ClickMessage = 0x00F5;

    /// <summary>The WM_SETTEXT message.</summary>
    internal const uint SetTextMessage = 0x000C;

    /// <summary>The button id of OK, and of Open, Save and Select Folder.</summary>
    internal const nuint Ok = 1;

    /// <summary>The button id of Cancel.</summary>
    internal const nuint Cancel = 2;

    /// <summary>The button id of Yes.</summary>
    internal const nuint Yes = 6;

    /// <summary>The button id of No.</summary>
    internal const nuint No = 7;

    /// <summary>The GW_ENABLEDPOPUP value, which finds the modal dialog of a window.</summary>
    private const uint EnabledPopup = 6;

    /// <summary>The WM_QUIT message.</summary>
    private const uint QuitMessage = 0x0012;

    /// <summary>How often the driver looks for the dialog.</summary>
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(50);

    /// <summary>How long the driver waits for the dialog, and for the dialog to take what it sends.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(20);

    /// <summary>Gets a value indicating whether this session can show dialogs to a person, which a service session cannot.</summary>
    internal static bool CanShowDialogs => Environment.UserInteractive;

    /// <summary>Waits for a window's modal dialog and answers it. The call that opens the dialog must run on the thread whose id is given.</summary>
    /// <param name="owner">The window the dialog opens over.</param>
    /// <param name="dialogThread">The id of the thread that runs the dialog.</param>
    /// <param name="answer">Answers the dialog; returns <see langword="true"/> once it is done, or <see langword="false"/> to be called again.</param>
    /// <returns>A task that completes once the dialog has been answered.</returns>
    /// <exception cref="TimeoutException">The dialog did not appear in time.</exception>
    internal static async Task AnswerAsync(long owner, uint dialogThread, Func<nint, bool> answer)
    {
        using var timeout = new CancellationTokenSource(Timeout);
        using var timer = new PeriodicTimer(PollInterval);
        try
        {
            var answered = false;
            var finished = false;
            while (!finished && await timer.WaitForNextTickAsync(timeout.Token))
            {
                var dialog = NativeMethods.GetWindow((nint)owner, EnabledPopup);

                // Windows gives back the window itself while it has no enabled popup.
                var shown = dialog != 0 && dialog != (nint)owner;

                // Once answered, keep going until the dialog has gone, answering again if it did not take the first time.
                finished = answered && !shown;
                answered = shown ? answer(dialog) || answered : answered;
            }
        }
        catch (OperationCanceledException)
        {
            // Nothing answered in time: end the dialog's message loop so the test fails instead of hanging.
            _ = NativeMethods.PostThreadMessage(dialogThread, QuitMessage, 0, 0);
            throw new TimeoutException("The dialog was not answered in time.");
        }
    }

    /// <summary>Presses a button of a dialog.</summary>
    /// <param name="dialog">The dialog.</param>
    /// <param name="button">The button's id.</param>
    /// <returns><see langword="true"/> once the press was sent; <see langword="false"/> while the dialog has no buttons yet.</returns>
    internal static bool Press(nint dialog, nuint button)
    {
        // A dialog that has just appeared has no buttons yet and would ignore the press.
        if (Descendants(dialog, "Button").Count == 0)
        {
            return false;
        }

        // The message box only reacts to a click on its own button, so click that when the dialog has it.
        var control = NativeMethods.GetDialogItem(dialog, (int)button);
        _ = control == 0
            ? NativeMethods.SendMessage(dialog, CommandMessage, button, 0)
            : NativeMethods.SendMessage(control, ClickMessage, 0, 0);
        return true;
    }

    /// <summary>Types text into the file name box of a file dialog and presses its main button.</summary>
    /// <param name="dialog">The dialog.</param>
    /// <param name="text">The text, such as a path.</param>
    /// <returns><see langword="true"/> once the text was typed and the button pressed; <see langword="false"/> while the dialog has no file name box yet.</returns>
    internal static bool TypeAndAccept(nint dialog, string text)
    {
        var box = FileNameBox(dialog);
        if (box == 0)
        {
            return false;
        }

        _ = NativeMethods.SendMessageText(box, SetTextMessage, 0, text);
        return Press(dialog, Ok);
    }

    /// <summary>Finds the box a file dialog takes a file name in: the text field inside its drop-down.</summary>
    /// <param name="dialog">The dialog.</param>
    /// <returns>The text field, or 0 while the dialog has none.</returns>
    private static nint FileNameBox(nint dialog)
    {
        var combos = Descendants(dialog, "ComboBox");
        var box = combos.SelectMany(static combo => Descendants(combo, "Edit")).FirstOrDefault();

        // A dialog whose drop-downs are all plain lists, such as the file type list, keeps the file name in a plain Edit child of the
        // dialog. A dialog with no drop-down yet is still being built, so it has no box to give.
        return box != 0 || combos.Count == 0 ? box : Descendants(dialog, "Edit").FirstOrDefault();
    }

    /// <summary>Lists the descendants of a window with a window class.</summary>
    /// <param name="parent">The window.</param>
    /// <param name="className">The window class.</param>
    /// <returns>The matching windows.</returns>
    private static unsafe List<nint> Descendants(nint parent, string className)
    {
        List<nint> all = [];
        var handle = GCHandle.Alloc(all);
        try
        {
            _ = NativeMethods.EnumChildWindows(parent, &Collect, GCHandle.ToIntPtr(handle));
        }
        finally
        {
            handle.Free();
        }

        return [.. all.Where(window => ClassOf(window) == className)];
    }

    /// <summary>Reads the window class of a window.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The class name.</returns>
    private static unsafe string ClassOf(nint window)
    {
        const int capacity = 256;
        char* name = stackalloc char[capacity];
        var length = NativeMethods.GetClassName(window, name, capacity);
        return new(name, 0, length);
    }

    /// <summary>Gathers each window an enumeration finds.</summary>
    /// <param name="window">The window.</param>
    /// <param name="reference">The handle of the list the windows go in.</param>
    /// <returns>Nonzero to go on.</returns>
    [UnmanagedCallersOnly]
    private static int Collect(nint window, nint reference)
    {
        ((List<nint>)GCHandle.FromIntPtr(reference).Target!).Add(window);
        return 1;
    }
}
