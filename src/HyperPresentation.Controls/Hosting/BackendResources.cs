// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Text;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Hosting;

/// <summary>The cached shapes and text made for one render backend; both are surfaces of that backend.</summary>
/// <param name="Backend">The backend the surfaces belong to.</param>
/// <param name="Shapes">The cached shapes.</param>
/// <param name="Text">The text painter.</param>
[DebuggerDisplay("BackendResources: {Backend}")]
public sealed record BackendResources(IRenderBackend Backend, ShapeCache Shapes, FontTextPainter Text) : IDisposable
{
    /// <summary>Makes new shapes and text for a backend.</summary>
    /// <param name="backend">The backend.</param>
    /// <returns>The resources, owned by the caller.</returns>
    public static BackendResources Create(IRenderBackend backend) => new(backend, new(backend.Surfaces), new(backend.Surfaces));

    /// <inheritdoc/>
    public void Dispose()
    {
        Text.Dispose();
        Shapes.Dispose();
    }
}
