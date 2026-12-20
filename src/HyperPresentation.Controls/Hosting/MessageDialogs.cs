// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Advanced;

namespace HyperPresentation.Controls.Hosting;

/// <summary>
/// Shows message boxes: the system's own where the platform has one (Windows and macOS), so it reads, sounds and orders its buttons
/// as the platform does, and otherwise a drawn dialog with the buttons in the desktop's order.
/// </summary>
public static class MessageDialogs
{
    /// <summary>Shows a message over a window when subscribed to, and reports the button chosen.</summary>
    /// <param name="window">The window.</param>
    /// <param name="request">The message.</param>
    /// <returns>The button chosen, once.</returns>
    public static IObservable<MessageResult> Show(UiWindow window, MessageRequest request)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(request);
        return window.Platform.ShowMessage(request) ?? ShowDrawn(window.Host, request);
    }

    /// <summary>Shows a message as a drawn dialog over a tree when subscribed to, and reports the button chosen.</summary>
    /// <param name="host">The tree's host.</param>
    /// <param name="request">The message.</param>
    /// <returns>The button chosen, once; closing the dialog with Escape answers as <see cref="MessageRequest.Dismissed"/>.</returns>
    public static IObservable<MessageResult> ShowDrawn(ElementHost host, MessageRequest request)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(request);
        return new DeferSignal<MessageResult>(() => Open(host, request));
    }

    /// <summary>Builds the dialog for one subscriber.</summary>
    /// <param name="host">The tree's host.</param>
    /// <param name="request">The message.</param>
    /// <returns>The button chosen.</returns>
    private static IObservable<MessageResult> Open(ElementHost host, MessageRequest request)
    {
        var dialog = new Dialog { Title = request.Title };
        dialog.Add(new Label { Text = request.Message });
        var buttons = new DialogButtons();
        var dismissed = request.Dismissed;
        var answers = new List<IObservable<MessageResult>> { new FusedMapSignal<RxVoid, MessageResult>(dialog.Closed, _ => dismissed) };
        foreach (var answer in AnswersOf(request.Buttons))
        {
            var button = new Button { Text = TitleOf(answer), IsDefault = answer is MessageResult.Ok or MessageResult.Yes };
            buttons.Add(button);
            answers.Add(new FusedMapSignal<RxVoid, MessageResult>(button.Clicked, _ => answer));
        }

        dialog.Add(buttons);
        return DialogAnswers.Show(host, dialog, new DrawnDialog(dialog, null), new MergeSignal<MessageResult>(answers));
    }

    /// <summary>Gets the answers in the order they are listed; the dialog's button row puts the default where the desktop does.</summary>
    /// <param name="buttons">The buttons offered.</param>
    /// <returns>The answers.</returns>
    private static MessageResult[] AnswersOf(MessageButtons buttons) => buttons switch
    {
        MessageButtons.OkCancel => [MessageResult.Cancel, MessageResult.Ok],
        MessageButtons.YesNo => [MessageResult.No, MessageResult.Yes],
        MessageButtons.YesNoCancel => [MessageResult.Cancel, MessageResult.No, MessageResult.Yes],
        _ => [MessageResult.Ok],
    };

    /// <summary>Gets a button's label.</summary>
    /// <param name="answer">The answer it gives.</param>
    /// <returns>The label.</returns>
    private static string TitleOf(MessageResult answer) => answer switch
    {
        MessageResult.Cancel => "Cancel",
        MessageResult.Yes => "Yes",
        MessageResult.No => "No",
        _ => "OK",
    };
}
