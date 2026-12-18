// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.InteropServices;

namespace HyperPresentation.Rendering.Direct3D.Interop;

/// <summary>D3D11_VIEWPORT, in the field order and layout of the C structure.</summary>
/// <param name="X">The left edge.</param>
/// <param name="Y">The top edge.</param>
/// <param name="Width">The width.</param>
/// <param name="Height">The height.</param>
/// <param name="MinDepth">The nearest depth.</param>
/// <param name="MaxDepth">The farthest depth.</param>
/// <remarks>Internal: it mirrors a native operating system structure, so its layout is fixed by the platform.</remarks>
[DebuggerDisplay("{ToString(),nq}")]
[StructLayout(LayoutKind.Sequential)]
public readonly record struct Viewport(float X, float Y, float Width, float Height, float MinDepth, float MaxDepth);
