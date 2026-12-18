// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.InteropServices;

namespace HyperPresentation.Rendering.Metal.ObjectiveC;

/// <summary>Core Graphics' <c>CGSize</c>: two <c>CGFloat</c> values, which are 64 bit on every Mac .NET runs on.</summary>
/// <param name="Width">The width, in points or pixels as the call says.</param>
/// <param name="Height">The height.</param>
[StructLayout(LayoutKind.Sequential)]
[DebuggerDisplay("CoreGraphicsSize: {Width} x {Height}")]
public readonly record struct CoreGraphicsSize(double Width, double Height);
