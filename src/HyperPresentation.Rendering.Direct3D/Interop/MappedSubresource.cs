// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.InteropServices;

namespace HyperPresentation.Rendering.Direct3D.Interop;

/// <summary>D3D11_MAPPED_SUBRESOURCE, in the field order and layout of the C structure.</summary>
/// <param name="Data">The address of the mapped memory, which <see cref="MappedMemory.AsSpan"/> turns into a span.</param>
/// <param name="RowPitch">The bytes per row.</param>
/// <param name="DepthPitch">The bytes per slice.</param>
[DebuggerDisplay("{ToString(),nq}")]
[StructLayout(LayoutKind.Sequential)]
public readonly record struct MappedSubresource(ulong Data, uint RowPitch, uint DepthPitch);
