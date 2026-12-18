// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Gives text that is written into a reusable buffer the string the text layer needs, which is keyed by string. A text seen before
/// costs a lookup by span and no allocation; a new one makes its string once. It holds a bounded number and starts again when full,
/// so its memory never grows.
/// </summary>
[DebuggerDisplay("TextInterner: {_texts.Count} of {_capacity}")]
public sealed class TextInterner
{
    /// <summary>The texts held.</summary>
    private readonly HashSet<string> _texts = [];

    /// <summary>The most texts held before it starts again.</summary>
    private readonly int _capacity;

    /// <summary>Initializes a new instance of the <see cref="TextInterner"/> class.</summary>
    /// <param name="capacity">The most texts to hold.</param>
    public TextInterner(int capacity) => _capacity = capacity;

    /// <summary>Gets the string for some text.</summary>
    /// <param name="text">The text.</param>
    /// <returns>A string of the same characters, the same one each time while it is held.</returns>
    public string Intern(ReadOnlySpan<char> text)
    {
        var lookup = _texts.GetAlternateLookup<ReadOnlySpan<char>>();
        if (lookup.TryGetValue(text, out var held))
        {
            return held;
        }

        if (_texts.Count >= _capacity)
        {
            _texts.Clear();
        }

        var made = new string(text);
        _ = _texts.Add(made);
        return made;
    }
}
