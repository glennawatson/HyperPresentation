// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Rendering.Metal.ObjectiveC;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Rendering.Metal.Interop;

/// <summary>Makes the vertex buffers of a device's frame slots.</summary>
/// <param name="Holds">Gives each buffer back.</param>
/// <param name="Device">The GPU.</param>
/// <param name="Options">Where the buffers' memory lives; the CPU writes them, so it must be memory the CPU reaches.</param>
[DebuggerDisplay("VertexBufferFactory: {Device}")]
public readonly record struct VertexBufferFactory(IObjectiveCHolds Holds, ObjectiveCObject Device, MetalResourceOptions Options) : IBufferFactory<ObjectiveCReference>
{
    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ObjectiveCReference? Create(int capacity) =>
        MetalObjects.CreateBuffer(Holds, Device, (nuint)capacity * (nuint)Unsafe.SizeOf<QuadVertex>(), Options);
}
