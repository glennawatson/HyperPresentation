// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Text.Shaping;

/// <summary>The room one isolating run sequence is resolved in: its characters gathered in order, since a sequence may skip over isolates.</summary>
/// <param name="types">Room for the type of each character of a sequence, as the rules change it.</param>
/// <param name="original">Room for the type of each character of a sequence as the standard classes it.</param>
/// <param name="codePoints">Room for each character of a sequence.</param>
/// <param name="closes">Room for where each opening bracket of a sequence closes.</param>
/// <remarks>It lives for one pass over a line, on the stack, and is internal because it is only the working room of that pass.</remarks>
internal readonly ref struct BidiScratch(Span<BidiClass> types, Span<BidiClass> original, Span<int> codePoints, Span<int> closes)
{
    /// <summary>Gets room for the type of each character, as the rules change it.</summary>
    internal Span<BidiClass> Types { get; } = types;

    /// <summary>Gets room for the type of each character as the standard classes it.</summary>
    internal Span<BidiClass> Original { get; } = original;

    /// <summary>Gets room for each character.</summary>
    internal Span<int> CodePoints { get; } = codePoints;

    /// <summary>Gets room for where each opening bracket closes.</summary>
    internal Span<int> Closes { get; } = closes;
}
