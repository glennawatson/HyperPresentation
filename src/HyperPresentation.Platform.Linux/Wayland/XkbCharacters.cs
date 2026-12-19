// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Platform.Linux.Wayland;

/// <summary>Tells the characters of a keyboard layout apart.</summary>
internal static class XkbCharacters
{
    /// <summary>Tells whether a byte is part of a word: a name, a number or a key symbol.</summary>
    /// <param name="value">The byte.</param>
    /// <returns><see langword="true"/> for letters, digits and the marks names contain.</returns>
    internal static bool IsWord(byte value) => char.IsAsciiLetterOrDigit((char)value) || value is (byte)'_' or (byte)'+' or (byte)'-' or (byte)'.';
}
