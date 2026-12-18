// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.InteropServices;

namespace HyperPresentation.Rendering.Direct3D12.Interop;

/// <summary>The native D3D12_SHADER_BYTECODE structure, in the field order and layout of the C structure.</summary>
/// <param name="Code">The bytecode.</param>
/// <param name="Length">The bytecode length.</param>
[DebuggerDisplay("{ToString(),nq}")]
[StructLayout(LayoutKind.Sequential)]
public readonly record struct ShaderBytecode(
    ulong Code,
    ulong Length);
