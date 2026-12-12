// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using Microsoft.Extensions.Logging;

namespace HyperPresentation.Controls.Declarative;

/// <summary>
/// A view built from a JSON layout that binds to a view model. The layout generator implements it on every layout that names a
/// <c>viewModel</c>, so item, content and dialog bindings can build and bind one view per view model.
/// </summary>
/// <typeparam name="TViewModel">The view model type.</typeparam>
public interface IView<in TViewModel>
{
    /// <summary>Gets the view's top element, built the first time it is asked for.</summary>
    IElement Root { get; }

    /// <summary>Links the elements to a view model.</summary>
    /// <param name="viewModel">The view model.</param>
    /// <param name="logger">The logger a failure that ends a binding is reported to.</param>
    /// <returns>The subscriptions; dispose them to unlink the view.</returns>
    IDisposable Bind(TViewModel viewModel, ILogger logger);
}
