// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Declarative;
using HyperPresentation.Controls.Elements;
using Microsoft.Extensions.Logging;

namespace HyperPresentation.Controls.Binding;

/// <summary>A view's elements and the bindings that link them to one view model; disposing it ends both.</summary>
/// <param name="Root">The view's top element.</param>
/// <param name="Bindings">The view's bindings.</param>
[DebuggerDisplay("BoundView: {Root}")]
public sealed record BoundView(IElement Root, IDisposable Bindings) : IDisposable
{
    /// <summary>Builds a view's elements and binds them to a view model.</summary>
    /// <typeparam name="TViewModel">The view model type.</typeparam>
    /// <param name="view">A new view.</param>
    /// <param name="viewModel">The view model.</param>
    /// <param name="logger">The logger a failure that ends a binding is reported to.</param>
    /// <returns>The bound view.</returns>
    public static BoundView Of<TViewModel>(IView<TViewModel> view, TViewModel viewModel, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(logger);
        return new(view.Root, view.Bind(viewModel, logger));
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        Bindings.Dispose();
        Root.Dispose();
    }
}
