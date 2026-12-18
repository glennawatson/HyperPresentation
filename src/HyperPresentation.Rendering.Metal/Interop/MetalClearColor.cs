// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.InteropServices;

namespace HyperPresentation.Rendering.Metal.Interop;

/// <summary>Metal's <c>MTLClearColor</c>: red, green, blue and alpha as <c>double</c> values from 0 to 1, 32 bytes.</summary>
/// <param name="Red">The red channel.</param>
/// <param name="Green">The green channel.</param>
/// <param name="Blue">The blue channel.</param>
/// <param name="Alpha">The alpha channel.</param>
[StructLayout(LayoutKind.Sequential)]
[DebuggerDisplay("MetalClearColor: {Red}, {Green}, {Blue}, {Alpha}")]
public readonly record struct MetalClearColor(double Red, double Green, double Blue, double Alpha);
