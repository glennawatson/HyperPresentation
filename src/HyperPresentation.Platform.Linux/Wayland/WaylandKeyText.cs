// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Platform.Linux.Wayland;

/// <summary>Tells what a key types.</summary>
internal static class WaylandKeyText
{
    /// <summary>The first key symbol of the number pad keys that type a character.</summary>
    private const uint FirstPadSymbol = 0xFFAA;

    /// <summary>The last key symbol of the number pad keys that type a character.</summary>
    private const uint LastPadSymbol = 0xFFB9;

    /// <summary>What a number pad key symbol is larger than its character by.</summary>
    private const uint PadSymbolOffset = 0xFF80;

    /// <summary>Tells whether a key symbol is a number pad key that types a character.</summary>
    /// <param name="symbol">The key symbol.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    internal static bool IsPad(uint symbol) => symbol is >= FirstPadSymbol and <= LastPadSymbol;

    /// <summary>Finds the character a key symbol types.</summary>
    /// <param name="symbol">The key symbol.</param>
    /// <returns>The Unicode scalar value, or 0.</returns>
    internal static uint ToCharacter(uint symbol) => IsPad(symbol) ? symbol - PadSymbolOffset : X11.X11Input.ToScalar(symbol);
}
