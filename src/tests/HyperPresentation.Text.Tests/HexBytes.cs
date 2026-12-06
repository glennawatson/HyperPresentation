// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Text.Tests;

/// <summary>Turns hexadecimal text into bytes, so a test can write the exact bytes it feeds a reader.</summary>
internal static class HexBytes
{
    /// <summary>Parses hexadecimal text.</summary>
    /// <param name="hex">The text; spaces are ignored.</param>
    /// <returns>The bytes.</returns>
    internal static byte[] Parse(string hex) =>
        Convert.FromHexString(hex.Replace(" ", string.Empty, StringComparison.Ordinal));
}
