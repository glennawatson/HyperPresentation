// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.InteropServices;

namespace HyperPresentation.Rendering.Direct3D12.Interop;

/// <summary>
/// The native D3D12_RANGE structure, in the field order and layout of the C structure. A range that ends at or before its start is empty.
/// </summary>
/// <param name="Begin">The offset of the first byte, a SIZE_T.</param>
/// <param name="End">The offset after the last byte, a SIZE_T.</param>
[DebuggerDisplay("{ToString(),nq}")]
[StructLayout(LayoutKind.Sequential)]
public readonly record struct MemoryRange(ulong Begin, ulong End);
