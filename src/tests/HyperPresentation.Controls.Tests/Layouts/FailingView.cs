// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Declarative;
using HyperPresentation.Controls.Elements;
using Microsoft.Extensions.Logging;

namespace HyperPresentation.Controls.Tests.Layouts;

/// <summary>A view whose binding fails.</summary>
public sealed class FailingView : IView<object>, IDisposable
{
    /// <summary>The view's tree.</summary>
    private readonly Column _root = new();

    /// <inheritdoc/>
    public IElement Root => _root;

    /// <inheritdoc/>
    public IDisposable Bind(object viewModel, ILogger logger) => throw new InvalidOperationException("Cannot bind.");

    /// <inheritdoc/>
    public void Dispose() => _root.Dispose();
}
