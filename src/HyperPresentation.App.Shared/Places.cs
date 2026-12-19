// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;

namespace HyperPresentation.App.Description;

/// <summary>Counts characters forward through the bytes, as places are asked for in order.</summary>
/// <param name="bytes">The bytes.</param>
/// <param name="skipped">The characters before them.</param>
internal sealed class Places(byte[] bytes, int skipped)
{
    /// <summary>The bytes counted.</summary>
    private int _byte;

    /// <summary>The characters they make.</summary>
    private int _character = skipped;

    /// <summary>Gets the character a byte starts.</summary>
    /// <param name="place">The byte, never before the last one asked about.</param>
    /// <returns>The character's place.</returns>
    internal int Of(int place)
    {
        _character += Encoding.UTF8.GetCharCount(bytes, _byte, place - _byte);
        _byte = place;
        return _character;
    }
}
