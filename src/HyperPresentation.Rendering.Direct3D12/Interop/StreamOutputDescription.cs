// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.InteropServices;

namespace HyperPresentation.Rendering.Direct3D12.Interop;

/// <summary>The native D3D12_STREAM_OUTPUT_DESC, unused and zero, in the layout of the C structure.</summary>
/// <param name="Declarations">The declarations.</param>
/// <param name="DeclarationCount">The declaration count.</param>
/// <param name="Strides">The strides.</param>
/// <param name="StrideCount">The stride count.</param>
/// <param name="RasterizedStream">The rasterised stream.</param>
[DebuggerDisplay("{ToString(),nq}")]
[StructLayout(LayoutKind.Sequential)]
public readonly record struct StreamOutputDescription(
    ulong Declarations,
    uint DeclarationCount,
    ulong Strides,
    uint StrideCount,
    uint RasterizedStream);
