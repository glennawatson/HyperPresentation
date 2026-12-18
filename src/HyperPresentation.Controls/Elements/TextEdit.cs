// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// An edit a <see cref="TextField"/> is about to make: the characters from <see cref="Start"/> for <see cref="Length"/> characters
/// of <see cref="Before"/> are replaced by <see cref="Inserted"/>. It holds the two texts the field already has, so making one costs
/// no allocation, and the inserted text is a span over the text after the edit.
/// </summary>
/// <param name="Before">The text as it is now.</param>
/// <param name="Start">The first character the edit replaces, in UTF-16 characters from the start of the text.</param>
/// <param name="Length">How many characters the edit replaces; 0 for a pure insertion.</param>
/// <param name="After">The text the edit would leave, after the field's mask and rules have shaped it.</param>
[DebuggerDisplay("TextEdit: {Length} at {Start} become {Inserted.Length} characters")]
public readonly record struct TextEdit(string Before, int Start, int Length, string After)
{
    /// <summary>Gets the text that goes in; empty for a deletion, and for an edit whose numbers do not fit its texts.</summary>
    public ReadOnlySpan<char> Inserted
    {
        get
        {
            var after = After ?? string.Empty;
            var length = after.Length - (Before ?? string.Empty).Length + Length;
            return Start >= 0 && length >= 0 && Start <= after.Length - length ? after.AsSpan(Start, length) : default;
        }
    }

    /// <summary>Gets the characters the edit replaces; empty for an edit whose numbers do not fit its texts.</summary>
    public ReadOnlySpan<char> Removed
    {
        get
        {
            var before = Before ?? string.Empty;
            return Start >= 0 && Length >= 0 && Start <= before.Length - Length ? before.AsSpan(Start, Length) : default;
        }
    }
}
