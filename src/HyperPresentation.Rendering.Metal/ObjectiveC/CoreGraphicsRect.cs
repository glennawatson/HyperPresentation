// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.InteropServices;

namespace HyperPresentation.Rendering.Metal.ObjectiveC;

/// <summary>Core Graphics' <c>CGRect</c>: an origin and a size of <c>CGFloat</c> values, 32 bytes.</summary>
/// <param name="X">The left edge.</param>
/// <param name="Y">The bottom edge, measured up from the bottom of the screen or view.</param>
/// <param name="Width">The width.</param>
/// <param name="Height">The height.</param>
[StructLayout(LayoutKind.Sequential)]
[DebuggerDisplay("CoreGraphicsRect: {X}, {Y}, {Width} x {Height}")]
public readonly record struct CoreGraphicsRect(double X, double Y, double Width, double Height);
