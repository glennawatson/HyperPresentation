// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Diagnostics;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Hosting;

/// <summary>
/// Asks the user for a colour: with the system's colour chooser where the platform has a modal one (Windows), and otherwise with a
/// drawn dialog of calm swatches, the same set a <see cref="ColorPicker"/> offers.
/// </summary>
public static class ColorDialogs
{
    /// <summary>Asks for a colour over a window when subscribed to.</summary>
    /// <param name="window">The window.</param>
    /// <param name="title">The heading of a drawn dialog.</param>
    /// <param name="initial">The colour it starts on, as ARGB.</param>
    /// <returns>The colour chosen as ARGB, or nothing when the user cancels.</returns>
    public static IObservable<uint> Show(UiWindow window, string title, uint initial)
    {
        ArgumentNullException.ThrowIfNull(window);
        return window.Platform.PickColor(initial) ?? ShowDrawn(window.Host, title, initial);
    }

    /// <summary>Asks for a colour with a drawn dialog of swatches when subscribed to.</summary>
    /// <param name="host">The tree's host.</param>
    /// <param name="title">The heading.</param>
    /// <param name="initial">The colour it starts on, as ARGB.</param>
    /// <returns>The colour chosen as ARGB, or nothing when the user cancels.</returns>
    public static IObservable<uint> ShowDrawn(ElementHost host, string title, uint initial)
    {
        ArgumentNullException.ThrowIfNull(host);
        return Signal.CreateWithState<uint, DrawnColor>(new(host, title ?? string.Empty, initial), static (shown, observer) => shown.Open(observer));
    }

    /// <summary>What a drawn colour dialog shows; each subscription shows its own dialog and answers once.</summary>
    /// <param name="Host">The tree's host.</param>
    /// <param name="Title">The heading.</param>
    /// <param name="Initial">The colour it starts on.</param>
    private sealed record DrawnColor(ElementHost Host, string Title, uint Initial)
    {
        /// <summary>Builds and shows the dialog, and reports the colour chosen.</summary>
        /// <param name="observer">The observer.</param>
        /// <returns>What closes the dialog and ends the subscriptions.</returns>
        internal SingleDisposable Open(IObserver<uint> observer)
        {
            var dialog = new Dialog { Title = Title };
            var answer = new DialogAnswer(dialog);
            var swatches = new ColorPicker { SelectedColor = Initial };
            var cancel = new Button { Text = "Cancel" };
            var ok = new Button { Text = "OK", IsDefault = true };
            var buttons = new DialogButtons();
            buttons.Add(cancel);
            buttons.Add(ok);
            dialog.Add(swatches);
            dialog.Add(buttons);
            var onError = LogMessages.SignalFailures(Host.Logger);
            var subscriptions = new MultipleDisposable
            {
                ok.Clicked.SubscribeSafe(_ => Answer(answer, observer, swatches.SelectedColor), onError),
                cancel.Clicked.SubscribeSafe(_ => Answer(answer, observer, null), onError),
                dialog.Closed.SubscribeSafe(_ => Answer(answer, observer, null), onError),
            };
            Host.ShowDialog(dialog);
            return subscriptions.DisposeWith(answer.TakeDown);
        }

        /// <summary>Reports the colour once, or nothing for a cancel.</summary>
        /// <param name="answer">The dialog's one answer.</param>
        /// <param name="observer">The observer.</param>
        /// <param name="color">The colour, or <see langword="null"/> for a cancel.</param>
        private static void Answer(DialogAnswer answer, IObserver<uint> observer, uint? color)
        {
            if (!answer.TryAnswer())
            {
                return;
            }

            if (color is { } chosen)
            {
                observer.OnNext(chosen);
            }

            observer.OnCompleted();
        }
    }
}
