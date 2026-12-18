// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.InteropServices;

namespace HyperPresentation.Rendering.Direct3D12.Interop;

/// <summary>The native DXGI_SAMPLE_DESC structure, in the field order and layout of the C structure.</summary>
/// <param name="Count">The samples per pixel.</param>
/// <param name="Quality">The sample quality.</param>
[DebuggerDisplay("{ToString(),nq}")]
[StructLayout(LayoutKind.Sequential)]
public readonly record struct SampleDescription(
    uint Count,
    uint Quality);
