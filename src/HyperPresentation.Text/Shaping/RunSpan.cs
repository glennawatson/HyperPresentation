// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Text.Shaping;

/// <summary>A shaped run of glyphs in the output.</summary>
/// <param name="Start">The index of its first glyph.</param>
/// <param name="Count">The number of glyphs.</param>
/// <param name="Level">The embedding level of its characters.</param>
internal readonly record struct RunSpan(int Start, int Count, byte Level);
