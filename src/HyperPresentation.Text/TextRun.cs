// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Rendering;

namespace HyperPresentation.Text;

/// <summary>A run of text drawn once into a surface of the render backend, to be placed in every frame that shows it.</summary>
/// <param name="Surface">The surface, or <see langword="null"/> for a run with nothing to draw.</param>
/// <param name="Width">The surface's width in pixels.</param>
/// <param name="Height">The surface's height in pixels: a line, with a pixel of room above and below.</param>
[DebuggerDisplay("TextRun: {Width} x {Height}")]
public readonly record struct TextRun(IRenderSurface? Surface, int Width, int Height);
