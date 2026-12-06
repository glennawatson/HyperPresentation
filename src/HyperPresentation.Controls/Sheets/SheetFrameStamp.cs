// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Sheets;

/// <summary>What a frame's look-ahead requests depended on, so a frame that would find the same can skip them.</summary>
/// <param name="Generation">The render generation.</param>
/// <param name="First">The first sheet drawn.</param>
/// <param name="Last">The last sheet drawn.</param>
/// <param name="Down">Whether the reader was scrolling towards the end.</param>
/// <param name="Easing">Whether a zoom was easing.</param>
/// <param name="Count">The tiles cached.</param>
/// <param name="Bytes">The bytes cached.</param>
/// <param name="PreviewBytes">The bytes of previews cached.</param>
[DebuggerDisplay("SheetFrameStamp: generation {Generation}, sheets {First}-{Last}")]
public readonly record struct SheetFrameStamp(int Generation, int First, int Last, bool Down, bool Easing, int Count, long Bytes, long PreviewBytes);
