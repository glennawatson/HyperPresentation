// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Text.Shaping;

/// <summary>A line whose explicit direction controls are being resolved: what each character is, and what the controls made of it.</summary>
/// <param name="codePoints">The line's characters.</param>
/// <param name="original">The type of each character as the standard classes it.</param>
/// <param name="work">The type of each character after the controls: a control that is done with is boundary neutral, and a letter under an override reads the way the override says.</param>
/// <param name="matches">For an isolate's start the place of its end, for a matched end the place of its start, and otherwise a negative number.</param>
/// <param name="embedded">The level the controls set each character at, before its own type raises it.</param>
/// <param name="baseLevel">The paragraph level.</param>
/// <remarks>It lives for one pass over a line, on the stack, and is internal because it is only the working state of that pass.</remarks>
internal readonly ref struct BidiLine(
    ReadOnlySpan<int> codePoints,
    ReadOnlySpan<BidiClass> original,
    Span<BidiClass> work,
    Span<int> matches,
    Span<byte> embedded,
    byte baseLevel)
{
    /// <summary>Gets the line's characters.</summary>
    internal ReadOnlySpan<int> CodePoints { get; } = codePoints;

    /// <summary>Gets the type of each character as the standard classes it.</summary>
    internal ReadOnlySpan<BidiClass> Original { get; } = original;

    /// <summary>Gets the type of each character after the controls.</summary>
    internal Span<BidiClass> Work { get; } = work;

    /// <summary>Gets where each isolate's other end is, or a negative number.</summary>
    internal Span<int> Matches { get; } = matches;

    /// <summary>Gets the level the controls set each character at.</summary>
    internal Span<byte> Embedded { get; } = embedded;

    /// <summary>Gets the paragraph level.</summary>
    internal byte BaseLevel { get; } = baseLevel;
}
