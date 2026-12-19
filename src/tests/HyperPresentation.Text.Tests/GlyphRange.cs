// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Text.Tests;

/// <summary>A range of glyphs, and the group of the range, which a class table makes its class.</summary>
/// <param name="First">The first glyph.</param>
/// <param name="Last">The last glyph.</param>
/// <param name="Group">The group.</param>
public sealed record GlyphRange(int First, int Last, int Group);
