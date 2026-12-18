// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Binding;

/// <summary>The one view a panel shows for the current view model.</summary>
/// <typeparam name="T">The view model type.</typeparam>
[DebuggerDisplay("ContentViewSlot: {Current}")]
public sealed class ContentViewSlot<T> : IDisposable
{
    /// <summary>The panel.</summary>
    private readonly IPanel _panel;

    /// <summary>Builds and binds a view.</summary>
    private readonly Func<T, BoundView?> _create;

    /// <summary>Takes a failure.</summary>
    private readonly Action<Exception> _onError;

    /// <summary>The view shown, or <see langword="null"/>.</summary>
    private BoundView? _view;

    /// <summary>Initializes a new instance of the <see cref="ContentViewSlot{T}"/> class.</summary>
    /// <param name="panel">The panel.</param>
    /// <param name="create">Builds and binds a view.</param>
    /// <param name="onError">Takes a failure.</param>
    public ContentViewSlot(IPanel panel, Func<T, BoundView?> create, Action<Exception> onError)
    {
        ArgumentNullException.ThrowIfNull(panel);
        ArgumentNullException.ThrowIfNull(create);
        ArgumentNullException.ThrowIfNull(onError);
        _panel = panel;
        _create = create;
        _onError = onError;
    }

    /// <summary>Gets the view model shown, or the type's default.</summary>
    public T? Current { get; private set; }

    /// <summary>Gets the top element of the view shown, or <see langword="null"/>.</summary>
    public IElement? Root => _view?.Root;

    /// <summary>Gets or sets the subscription to the binding that gives the view models, ended with the slot.</summary>
    public IDisposable? Source { get; set; }

    /// <summary>Shows the view of a view model, unless it is already shown.</summary>
    /// <param name="viewModel">The view model, or <see langword="null"/> for none.</param>
    public void Show(T? viewModel)
    {
        if (_view is not null && EqualityComparer<T>.Default.Equals(viewModel, Current))
        {
            return;
        }

        Clear();
        Current = viewModel;
        if (viewModel is null)
        {
            return;
        }

        try
        {
            _view = _create(viewModel);
        }
        catch (Exception failure)
        {
            _onError(failure);
            return;
        }

        if (_view is null)
        {
            return;
        }

        _panel.Add(_view.Root);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        Source?.Dispose();
        Source = null;
        Clear();
    }

    /// <summary>Removes the view shown.</summary>
    private void Clear()
    {
        if (_view is not { } view)
        {
            return;
        }

        _view = null;
        Current = default;
        _ = _panel.Remove(view.Root);
        view.Dispose();
    }
}
