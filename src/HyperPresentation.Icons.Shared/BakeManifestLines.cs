// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Text;

namespace HyperPresentation.Icons;

/// <summary>Writes and reads the lines of a bake manifest.</summary>
internal static class BakeManifestLines
{
    /// <summary>The number of parts on the line of an icon.</summary>
    private const int Parts = 4;

    /// <summary>Encodes text as Base64 of its UTF-8, so it never holds a space or a line break.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The Base64.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static string Encode(string text) => Convert.ToBase64String(Encoding.UTF8.GetBytes(text));

    /// <summary>Decodes text <see cref="Encode"/> made.</summary>
    /// <param name="encoded">The Base64.</param>
    /// <returns>The text, or <see langword="null"/> when it is not Base64 of UTF-8.</returns>
    internal static string? Decode(string encoded)
    {
        try
        {
            return new UTF8Encoding(false, true).GetString(Convert.FromBase64String(encoded));
        }
        catch (FormatException)
        {
            return null;
        }
        catch (DecoderFallbackException)
        {
            return null;
        }
    }

    /// <summary>Reads one line of icon.</summary>
    /// <param name="line">The line.</param>
    /// <returns>The entry, or <see langword="null"/> when the line is not one.</returns>
    internal static ManifestEntry? ReadEntry(string line)
    {
        var parts = line.Split(' ');
        if (parts.Length != Parts || !int.TryParse(parts[2], out var status) || status < 0 || status > (int)BakeStatus.Refused)
        {
            return null;
        }

        var text = (BakeStatus)status == BakeStatus.Baked ? parts[3] : Decode(parts[3]);
        return Decode(parts[0]) is { } name && Decode(parts[1]) is { } file && text is not null ? new(name, file, (BakeStatus)status, text) : null;
    }
}
