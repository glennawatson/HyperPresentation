// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Text.Shaping;

/// <summary>What a shaper is asked to do with a run of text.</summary>
/// <param name="WritingMode">The direction text advances in. A vertical request lets the shaper pick vertical glyph forms ('vert' and 'vrt2').</param>
[DebuggerDisplay("ShapingOptions: {WritingMode}")]
internal sealed record ShapingOptions(WritingMode WritingMode)
{
    /// <summary>Gets the default options: horizontal writing and automatic language and script.</summary>
    internal static ShapingOptions Default { get; } = new(WritingMode.Horizontal);

    /// <summary>Gets the BCP 47 language of the text, or <see langword="null"/> to let the shaper decide.</summary>
    internal string? Language { get; init; }

    /// <summary>Gets the ISO 15924 script of the text, such as <c>Arab</c> or <c>Deva</c>, or <see langword="null"/> to let the shaper decide.</summary>
    internal string? Script { get; init; }

    /// <summary>Gets the base direction of the text; by default the direction of the first strong letter.</summary>
    internal TextDirection Direction { get; init; }

    /// <summary>Gets the features to turn on or off besides the ones the script uses by default, or <see langword="null"/> for none.</summary>
    internal IReadOnlyList<FontFeature>? Features { get; init; }
}
