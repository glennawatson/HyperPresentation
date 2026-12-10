// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Windowing.Tests;

/// <summary>One line for the blit to scale: a source row, the line's length, and where it starts and steps in the row.</summary>
/// <param name="Row">The source pixels.</param>
/// <param name="Length">The destination line's length in pixels.</param>
/// <param name="Start">The 16.16 source position of the first pixel.</param>
/// <param name="Step">The 16.16 source step per destination pixel.</param>
[DebuggerDisplay("LineCase: {Row.Length} to {Length}")]
internal sealed record LineCase(uint[] Row, int Length, int Start, int Step);
