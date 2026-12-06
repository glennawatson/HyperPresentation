// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Painting;

/// <summary>The size a control asks for.</summary>
/// <param name="Width">The width in device pixels.</param>
/// <param name="Height">The height in device pixels.</param>
[DebuggerDisplay("ControlSize: {Width} x {Height}")]
public readonly record struct ControlSize(double Width, double Height);
