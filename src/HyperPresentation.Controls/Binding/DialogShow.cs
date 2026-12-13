// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;

namespace HyperPresentation.Controls.Binding;

/// <summary>A dialog shown for each subscriber, made by <see cref="DialogViews.Show"/>.</summary>
[DebuggerDisplay("DialogShow")]
public sealed class DialogShow : IObservable<bool>
{
    /// <summary>An element in the window to show the dialog over.</summary>
    private readonly IElement _anchor;

    /// <summary>Builds and binds the view.</summary>
    private readonly Func<BoundView> _create;

    /// <summary>Initializes a new instance of the <see cref="DialogShow"/> class.</summary>
    /// <param name="anchor">An element in the window to show the dialog over.</param>
    /// <param name="create">Builds and binds the view.</param>
    public DialogShow(IElement anchor, Func<BoundView> create)
    {
        ArgumentNullException.ThrowIfNull(anchor);
        ArgumentNullException.ThrowIfNull(create);
        _anchor = anchor;
        _create = create;
    }

    /// <inheritdoc/>
    public IDisposable Subscribe(IObserver<bool> observer)
    {
        ArgumentNullException.ThrowIfNull(observer);
        if (ElementChanges.Owner(_anchor) is not { } host)
        {
            observer.OnError(new InvalidOperationException("The element a dialog is shown over is not in a window."));
            return new MultipleDisposable();
        }

        BoundView view;
        try
        {
            view = _create();
        }
        catch (Exception failure)
        {
            observer.OnError(failure);
            return new MultipleDisposable();
        }

        var dialog = DialogViews.Frame(view.Root);
        var shown = new MultipleDisposable();
        var owned = ReferenceEquals(dialog, view.Root) ? null : dialog;
        shown.Add(dialog.Closed.SubscribeSafe(
            _ =>
            {
                observer.OnNext(dialog.IsAccepted);
                observer.OnCompleted();
                shown.Dispose();
            },
            observer.OnError));
        shown.Add(new ShownDialog(dialog, view, owned));
        host.PushDialog(dialog);
        return shown;
    }
}
