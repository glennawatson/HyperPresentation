// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;

namespace HyperPresentation.Core.Input;

/// <summary>Reads a system's table of which key codes are which keys.</summary>
public static class KeyCodes
{
    /// <summary>Reads a table of entries such as <c>Left=25</c>: a key's name and its code in hexadecimal, separated by spaces or lines.</summary>
    /// <param name="table">The table.</param>
    /// <returns>The key of each code.</returns>
    /// <exception cref="ArgumentException">An entry names no key, or a code is written twice.</exception>
    /// <exception cref="FormatException">An entry has no code, or its code is not hexadecimal.</exception>
    public static Dictionary<uint, Key> Read(string table)
    {
        ArgumentNullException.ThrowIfNull(table);
        var keys = new Dictionary<uint, Key>();
        foreach (var entry in table.Split([' ', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            var equals = entry.IndexOf('=', StringComparison.Ordinal);
            if (equals < 0)
            {
                throw new FormatException($"\"{entry}\" has no code.");
            }

            keys.Add(uint.Parse(entry.AsSpan(equals + 1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture), Enum.Parse<Key>(entry.AsSpan(0, equals)));
        }

        return keys;
    }
}
