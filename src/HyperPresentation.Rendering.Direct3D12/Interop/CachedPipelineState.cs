// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.InteropServices;

namespace HyperPresentation.Rendering.Direct3D12.Interop;

/// <summary>The native D3D12_CACHED_PIPELINE_STATE, unused and zero, in the layout of the C structure.</summary>
/// <param name="Blob">The cached blob.</param>
/// <param name="Size">The blob size.</param>
[DebuggerDisplay("{ToString(),nq}")]
[StructLayout(LayoutKind.Sequential)]
public readonly record struct CachedPipelineState(
    ulong Blob,
    ulong Size);
