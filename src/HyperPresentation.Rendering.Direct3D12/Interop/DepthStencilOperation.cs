// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.InteropServices;

namespace HyperPresentation.Rendering.Direct3D12.Interop;

/// <summary>The native D3D12_DEPTH_STENCILOP_DESC structure, in the field order and layout of the C structure.</summary>
/// <param name="StencilFail">The operation when the stencil test fails.</param>
/// <param name="DepthFail">The operation when the depth test fails.</param>
/// <param name="Pass">The operation when both pass.</param>
/// <param name="Function">The stencil comparison.</param>
[DebuggerDisplay("{ToString(),nq}")]
[StructLayout(LayoutKind.Sequential)]
public readonly record struct DepthStencilOperation(
    uint StencilFail,
    uint DepthFail,
    uint Pass,
    uint Function);
