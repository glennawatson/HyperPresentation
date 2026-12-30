// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Testing.Scripts;

/// <summary>What a piece of a script is.</summary>
internal enum ScriptTokenKind
{
    /// <summary>A name or a keyword.</summary>
    Word = 0,

    /// <summary>A number.</summary>
    Number = 1,

    /// <summary>A mark of punctuation or an operator.</summary>
    Mark = 2,

    /// <summary>A comment, with its opening and closing marks.</summary>
    Comment = 3,

    /// <summary>A text in quotes, a template or a pattern, whose inside is not read.</summary>
    Text = 4,
}
