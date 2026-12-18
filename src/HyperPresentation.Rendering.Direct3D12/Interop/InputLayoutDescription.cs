// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.InteropServices;

namespace HyperPresentation.Rendering.Direct3D12.Interop;

/// <summary>The native D3D12_INPUT_LAYOUT_DESC structure, in the field order and layout of the C structure.</summary>
/// <param name="Elements">The element descriptions.</param>
/// <param name="Count">The number of elements.</param>
[DebuggerDisplay("{ToString(),nq}")]
[StructLayout(LayoutKind.Sequential)]
public readonly record struct InputLayoutDescription(
    ulong Elements,
    uint Count);
