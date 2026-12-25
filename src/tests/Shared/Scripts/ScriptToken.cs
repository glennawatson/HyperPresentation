// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Testing.Scripts;

/// <summary>One piece of a script: a word, a number, a mark, a comment or a text.</summary>
/// <param name="Kind">What the piece is.</param>
/// <param name="Text">The piece as it is written.</param>
/// <param name="Line">The line the piece starts on, counted from 1.</param>
/// <param name="Depth">How many braces are open where the piece starts.</param>
[DebuggerDisplay("{Kind} {Text} at line {Line}")]
internal readonly record struct ScriptToken(ScriptTokenKind Kind, string Text, int Line, int Depth)
{
    /// <summary>Gets how the piece changes what is open: 1 for an opening bracket, brace or parenthesis, -1 for a closing one, and 0 for anything else.</summary>
    internal int Nesting => Kind != ScriptTokenKind.Mark
        ? 0
        : Text switch
        {
            "(" or "[" or "{" => 1,
            ")" or "]" or "}" => -1,
            _ => 0,
        };

    /// <summary>Determines whether the piece is a given word.</summary>
    /// <param name="word">The word.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    internal bool IsWord(string word) => Kind == ScriptTokenKind.Word && Text == word;

    /// <summary>Determines whether the piece is a given mark.</summary>
    /// <param name="mark">The mark.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    internal bool IsMark(string mark) => Kind == ScriptTokenKind.Mark && Text == mark;
}
