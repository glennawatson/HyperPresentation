// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.InteropServices;

namespace HyperPresentation.Rendering.Direct3D12.Interop;

/// <summary>The native D3D12_VERTEX_BUFFER_VIEW structure, in the field order and layout of the C structure.</summary>
/// <param name="Location">The GPU address of the buffer.</param>
/// <param name="Size">The size of the view in bytes.</param>
/// <param name="Stride">The bytes per vertex.</param>
[DebuggerDisplay("{ToString(),nq}")]
[StructLayout(LayoutKind.Sequential)]
public readonly record struct VertexBufferView(
    ulong Location,
    uint Size,
    uint Stride);
