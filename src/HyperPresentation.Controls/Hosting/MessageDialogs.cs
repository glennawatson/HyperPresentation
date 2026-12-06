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

    /// <summary>One drawn message dialog: its tree, and whether it has been answered.</summary>
    /// <param name="host">The tree's host.</param>
    /// <param name="request">The message.</param>
    private sealed class DrawnMessage(ElementHost host, MessageRequest request)
    {
        /// <summary>One once the user has answered or the dialog was taken down, so the answer is reported once.</summary>
        private int _answered;

        /// <summary>The dialog, once shown.</summary>
        private Dialog? _dialog;

        /// <summary>Builds and shows the dialog, and reports the answer to an observer.</summary>
        /// <param name="observer">The observer.</param>
        /// <returns>What closes the dialog and ends the subscriptions.</returns>
        internal SingleDisposable Open(IObserver<MessageResult> observer)
        {
            var dialog = new Dialog { Title = request.Title };
            _dialog = dialog;
            dialog.Add(new Label { Text = request.Message });
            var buttons = new DialogButtons();
            var subscriptions = new MultipleDisposable();
            foreach (var answer in AnswersOf(request.Buttons))
            {
                var button = new Button { Text = TitleOf(answer), IsDefault = answer is MessageResult.Ok or MessageResult.Yes };
                buttons.Add(button);
                subscriptions.Add(button.Clicked.SubscribeSafe(_ => Answer(observer, dialog, answer), UiLog.Error));
            }

            dialog.Add(buttons);
            subscriptions.Add(dialog.Closed.SubscribeSafe(_ => Answer(observer, dialog, request.Dismissed), UiLog.Error));
            host.ShowDialog(dialog);
            return subscriptions.DisposeWith(TakeDown);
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

        /// <summary>Takes the dialog down when the subscription ends, answered or not.</summary>
        private void TakeDown()
        {
            _ = Interlocked.Exchange(ref _answered, 1);
            _dialog?.Close();
            _dialog?.Dispose();
            _dialog = null;
        }

        /// <summary>Reports the user's answer once and closes the dialog.</summary>
        /// <param name="observer">The observer.</param>
        /// <param name="dialog">The dialog.</param>
        /// <param name="answer">The answer.</param>
        private void Answer(IObserver<MessageResult> observer, Dialog dialog, MessageResult answer)
        {
            if (Interlocked.Exchange(ref _answered, 1) != 0)
            {
                return;
            }

            dialog.Close();
            observer.OnNext(answer);
            observer.OnCompleted();
        }
    }
}
