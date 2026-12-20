// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using ReactiveUI.Primitives.Advanced;

namespace HyperPresentation.Controls.Elements;

/// <summary>Shows a dialog that asks something, and gives its one answer.</summary>
public static class DialogAnswers
{
    /// <summary>Shows a dialog when subscribed to, and closes it with its first answer.</summary>
    /// <typeparam name="T">The answer's type.</typeparam>
    /// <param name="host">The host to show the dialog over.</param>
    /// <param name="dialog">The dialog, which must not be shown yet.</param>
    /// <param name="owned">What goes with the dialog, disposed once it answered or the subscription ends; it must take the dialog down.</param>
    /// <param name="answers">Every way the dialog can answer, including by closing.</param>
    /// <returns>The first answer, then completion; unsubscribing before that gives no answer. It serves one subscriber.</returns>
    public static IObservable<T> Show<T>(ElementHost host, Dialog dialog, IDisposable owned, IObservable<T> answers)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(dialog);
        ArgumentNullException.ThrowIfNull(owned);
        ArgumentNullException.ThrowIfNull(answers);

        // The answers are followed before the dialog shows, so one that closes as it appears is still heard.
        var shown = new MergeSignal<T>(answers, new DeferSignal<T>(() => Push<T>(host, dialog)));

        // The dialog is gone by the time its answer is told, so whoever hears it can show the next one.
        var answered = new TapSignal<T>(new TakeSignal<T>(shown, 1), _ => dialog.Close());
        return new UseSignal<IDisposable, T>(() => owned, _ => answered);
    }

    /// <summary>Shows the dialog.</summary>
    /// <typeparam name="T">The answer's type.</typeparam>
    /// <param name="host">The host to show the dialog over.</param>
    /// <param name="dialog">The dialog.</param>
    /// <returns>A signal with no answer of its own.</returns>
    private static ImmutableEmptySignal<T> Push<T>(ElementHost host, Dialog dialog)
    {
        host.PushDialog(dialog);
        return ImmutableEmptySignal<T>.Instance;
    }
}
