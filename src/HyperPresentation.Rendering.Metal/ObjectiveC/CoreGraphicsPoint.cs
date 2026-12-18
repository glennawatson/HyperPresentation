// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.InteropServices;

namespace HyperPresentation.Rendering.Metal.ObjectiveC;

/// <summary>Core Graphics' <c>CGPoint</c>: two <c>CGFloat</c> values, which are 64 bit on every Mac .NET runs on.</summary>
/// <param name="X">The x, in points.</param>
/// <param name="Y">The y, in points, measured up from the bottom.</param>
[StructLayout(LayoutKind.Sequential)]
[DebuggerDisplay("CoreGraphicsPoint: {X}, {Y}")]
public readonly record struct CoreGraphicsPoint(double X, double Y);
