// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Core.Rendering;

namespace HyperPresentation.Rendering.Web;

/// <summary>Makes the tiles of the browser backend. A tile gets its texture from whichever backend first draws it.</summary>
[DebuggerDisplay("WebSurfaceFactory")]
public sealed class WebSurfaceFactory : IRenderSurfaceFactory
{
    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IRenderSurface Create(int width, int height) => new WebTileSurface(width, height);
}
