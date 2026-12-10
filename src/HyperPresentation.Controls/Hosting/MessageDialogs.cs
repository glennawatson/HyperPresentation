// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Diagnostics;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using ReactiveUI.Primitives.Signals;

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
        return Signal.CreateWithState<MessageResult, DrawnMessage>(new(host, request), static (shown, observer) => shown.Open(observer));
    }

    /// <summary>What a drawn message dialog shows; each subscription shows its own dialog and answers once.</summary>
    /// <param name="Host">The tree's host.</param>
    /// <param name="Request">The message.</param>
    private sealed record DrawnMessage(ElementHost Host, MessageRequest Request)
    {
        /// <summary>Builds and shows the dialog, and reports the answer to an observer.</summary>
        /// <param name="observer">The observer.</param>
        /// <returns>What closes the dialog and ends the subscriptions.</returns>
        internal SingleDisposable Open(IObserver<MessageResult> observer)
        {
            var dialog = new Dialog { Title = Request.Title };
            var shown = new DialogAnswer(dialog);
            dialog.Add(new Label { Text = Request.Message });
            var buttons = new DialogButtons();
            var subscriptions = new MultipleDisposable();
            var onError = LogMessages.SignalFailures(Host.Logger);
            foreach (var answer in AnswersOf(Request.Buttons))
            {
                var button = new Button { Text = TitleOf(answer), IsDefault = answer is MessageResult.Ok or MessageResult.Yes };
                buttons.Add(button);
                subscriptions.Add(button.Clicked.SubscribeSafe(_ => Answer(shown, observer, answer), onError));
            }

            dialog.Add(buttons);
            var dismissed = Request.Dismissed;
            subscriptions.Add(dialog.Closed.SubscribeSafe(_ => Answer(shown, observer, dismissed), onError));
            Host.ShowDialog(dialog);
            return subscriptions.DisposeWith(shown.TakeDown);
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

        /// <summary>Reports the user's answer once.</summary>
        /// <param name="shown">The dialog's one answer.</param>
        /// <param name="observer">The observer.</param>
        /// <param name="answer">The answer.</param>
        private static void Answer(DialogAnswer shown, IObserver<MessageResult> observer, MessageResult answer)
        {
            if (!shown.TryAnswer())
            {
                return;
            }

            observer.OnNext(answer);
            observer.OnCompleted();
        }
    }
}
