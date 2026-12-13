// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Core.Rendering;

namespace HyperPresentation.Rendering.Direct3D12;

/// <summary>Makes the tiles of the Direct3D 12 backend.</summary>
/// <param name="retired">The queue disposed tiles leave their GPU texture on.</param>
[DebuggerDisplay("Direct3D12SurfaceFactory: {retired.Count} retired")]
public sealed class Direct3D12SurfaceFactory(ConcurrentQueue<Direct3D12Retired> retired) : IRenderSurfaceFactory
{
    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IRenderSurface Create(int width, int height) => new Direct3D12TileSurface(width, height, retired);
}
