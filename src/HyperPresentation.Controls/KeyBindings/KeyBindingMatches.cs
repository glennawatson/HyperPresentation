// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

namespace HyperPresentation.Controls.KeyBindings;

/// <summary>Matches key bindings with what is typed.</summary>
internal static class KeyBindingMatches
{
    /// <summary>Gets whether a word is inside a text, ignoring case.</summary>
    /// <param name="word">The word.</param>
    /// <param name="text">The text.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool Found(string word, string text) => text.Contains(word, StringComparison.OrdinalIgnoreCase);
}
