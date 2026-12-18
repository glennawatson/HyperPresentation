// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Core.Patterns;

/// <summary>One state of a table.</summary>
/// <param name="seeds">The instructions the last character led to, preferred first.</param>
/// <param name="atStart">Whether no character has been read.</param>
/// <param name="afterWord">Whether the last character is part of a word.</param>
/// <param name="accepts">Whether a match ends here when the text does.</param>
[DebuggerDisplay("PatternState: {Seeds.Length} instructions")]
internal sealed class PatternState(int[] seeds, bool atStart, bool afterWord, bool accepts)
{
    /// <summary>Gets the instructions the last character led to.</summary>
    internal int[] Seeds => seeds;

    /// <summary>Gets a value indicating whether no character has been read.</summary>
    internal bool AtStart => atStart;

    /// <summary>Gets a value indicating whether the last character is part of a word.</summary>
    internal bool AfterWord => afterWord;

    /// <summary>Gets a value indicating whether a match ends here when the text does.</summary>
    internal bool Accepts => accepts;

    /// <summary>Gets what is waited on before another character, and before one that is part of a word, once worked out.</summary>
    internal int[]?[] Waiting { get; } = new int[]?[1 + 1];
}
