// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Advanced;

namespace HyperPresentation.Controls.Binding;

/// <summary>
/// Shows a view as a modal dialog over the window an element is in, for the code a JSON layout generates to answer a view model's
/// request for a dialog. A view whose top element is a <see cref="Dialog"/> is shown as it is; any other view is framed in one.
/// </summary>
public static class DialogViews
{
    /// <summary>Shows a view as a dialog when subscribed, and reports how it closed.</summary>
    /// <param name="anchor">An element in the window to show the dialog over.</param>
    /// <param name="create">Builds and binds the view.</param>
    /// <returns>
    /// One value when the dialog closes, <see langword="true"/> when it was accepted, then completion. The view is disposed once
    /// it closes, or when the subscription is disposed first, which closes it.
    /// </returns>
    public static IObservable<bool> Show(IElement anchor, Func<BoundView> create)
    {
        ArgumentNullException.ThrowIfNull(anchor);
        ArgumentNullException.ThrowIfNull(create);
        return new DeferSignal<bool>(() => Open(anchor, create));
    }

    /// <summary>Gets the dialog to show a view in: its own top element when that is a dialog, otherwise a new dialog holding it.</summary>
    /// <param name="root">The view's top element.</param>
    /// <returns>The dialog.</returns>
    public static Dialog Frame(IElement root)
    {
        ArgumentNullException.ThrowIfNull(root);
        if (root is Dialog dialog)
        {
            return dialog;
        }

        var frame = new Dialog();
        frame.Add(root);
        return frame;
    }

    /// <summary>Builds the view and the dialog that shows it.</summary>
    /// <param name="anchor">An element in the window to show the dialog over.</param>
    /// <param name="create">Builds and binds the view.</param>
    /// <returns>The signal of how the dialog closed, which shows it.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the element is not in a window.</exception>
    private static IObservable<bool> Open(IElement anchor, Func<BoundView> create)
    {
        if (ElementChanges.Owner(anchor) is not { } host)
        {
            throw new InvalidOperationException("The element a dialog is shown over is not in a window.");
        }

        var view = create();
        var dialog = Frame(view.Root);
        var shown = new ShownDialog(dialog, view, ReferenceEquals(dialog, view.Root) ? null : dialog);
        return DialogAnswers.Show(host, dialog, shown, new FusedMapSignal<RxVoid, bool>(dialog.Closed, _ => dialog.IsAccepted));
    }
}
