// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Windowing.Tests;

/// <summary>A source drawn into a frame line by line: the source's size, the drawn rectangle's size, where it starts and whether it is opaque.</summary>
/// <param name="SourceWidth">The source width.</param>
/// <param name="SourceHeight">The source height.</param>
/// <param name="TargetWidth">The drawn width.</param>
/// <param name="TargetHeight">The drawn height, which is also the frame's height.</param>
/// <param name="X">The left of the drawn rectangle in the frame, which may lie outside it.</param>
/// <param name="Opaque">Whether the draw may copy rather than blend.</param>
[DebuggerDisplay("DrawRequestCase: {SourceWidth}x{SourceHeight} to {TargetWidth}x{TargetHeight} at {X}")]
internal sealed record DrawRequestCase(int SourceWidth, int SourceHeight, int TargetWidth, int TargetHeight, int X, bool Opaque);
