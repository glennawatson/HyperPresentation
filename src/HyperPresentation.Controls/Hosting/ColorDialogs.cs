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

    /// <summary>One drawn colour dialog.</summary>
    /// <param name="host">The tree's host.</param>
    /// <param name="title">The heading.</param>
    /// <param name="initial">The colour it starts on.</param>
    private sealed class DrawnColor(ElementHost host, string title, uint initial)
    {
        /// <summary>One once the user has answered or the dialog was taken down.</summary>
        private int _answered;

        /// <summary>The dialog, once shown.</summary>
        private Dialog? _dialog;

        /// <summary>Builds and shows the dialog, and reports the colour chosen.</summary>
        /// <param name="observer">The observer.</param>
        /// <returns>What closes the dialog and ends the subscriptions.</returns>
        internal SingleDisposable Open(IObserver<uint> observer)
        {
            var dialog = new Dialog { Title = title };
            _dialog = dialog;
            var swatches = new ColorPicker { SelectedColor = initial };
            var cancel = new Button { Text = "Cancel" };
            var ok = new Button { Text = "OK", IsDefault = true };
            var buttons = new DialogButtons();
            buttons.Add(cancel);
            buttons.Add(ok);
            dialog.Add(swatches);
            dialog.Add(buttons);
            var subscriptions = new MultipleDisposable
            {
                ok.Clicked.SubscribeSafe(_ => Answer(observer, dialog, swatches.SelectedColor), UiLog.Error),
                cancel.Clicked.SubscribeSafe(_ => Answer(observer, dialog, null), UiLog.Error),
                dialog.Closed.SubscribeSafe(_ => Answer(observer, dialog, null), UiLog.Error),
            };
            host.ShowDialog(dialog);
            return subscriptions.DisposeWith(TakeDown);
        }

        /// <summary>Takes the dialog down when the subscription ends.</summary>
        private void TakeDown()
        {
            _ = Interlocked.Exchange(ref _answered, 1);
            _dialog?.Close();
            _dialog?.Dispose();
            _dialog = null;
        }

        /// <summary>Reports the colour once, or nothing for a cancel, and closes the dialog.</summary>
        /// <param name="observer">The observer.</param>
        /// <param name="dialog">The dialog.</param>
        /// <param name="color">The colour, or <see langword="null"/> for a cancel.</param>
        private void Answer(IObserver<uint> observer, Dialog dialog, uint? color)
        {
            if (Interlocked.Exchange(ref _answered, 1) != 0)
            {
                return;
            }

            dialog.Close();
            if (color is { } chosen)
            {
                observer.OnNext(chosen);
            }

            observer.OnCompleted();
        }
    }
}
