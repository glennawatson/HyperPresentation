// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;

namespace HyperPresentation.Icons;

/// <summary>The baked icons of one layout for one end point, as the build's bake wrote them for the generator to read.</summary>
/// <param name="Layout">The layout file's path.</param>
/// <param name="EndPoint">The end point's name.</param>
/// <param name="Entries">The entries, in the order the layout declares its icons.</param>
[DebuggerDisplay("BakeManifest: {Layout} {Entries.Length} icons")]
public sealed record BakeManifest(string Layout, string EndPoint, EquatableArray<ManifestEntry> Entries)
{
    /// <summary>The file extension of a manifest.</summary>
    public static readonly string Extension = ".hpicons";

    /// <summary>The first line of a manifest.</summary>
    private const string Header = "hpicons 1";

    /// <summary>The number of lines a manifest has before its icons.</summary>
    private const int HeadLines = 3;

    /// <summary>The number of parts on the line of an icon.</summary>
    private const int Parts = 4;

    /// <summary>Reads a manifest.</summary>
    /// <param name="text">The manifest's text.</param>
    /// <returns>The manifest, or <see langword="null"/> when the text is not one.</returns>
    public static BakeManifest? Read(string text)
    {
        var lines = text.Split('\n');
        if (lines.Length < HeadLines + 1 || lines[0] != Header)
        {
            return null;
        }

        var entries = new List<ManifestEntry>();
        for (var i = HeadLines; i < lines.Length; i++)
        {
            if (lines[i].Length == 0)
            {
                continue;
            }

            if (ReadEntry(lines[i]) is not { } entry)
            {
                return null;
            }

            entries.Add(entry);
        }

        return Decode(lines[1]) is { } layout && Decode(lines[2]) is { } endPoint ? new(layout, endPoint, new(entries.ToArray())) : null;
    }

    /// <summary>Writes a manifest as text: a header, the layout and the end point, then one line for each icon. Text that could hold line breaks is in Base64.</summary>
    /// <returns>The manifest's text.</returns>
    public string Write()
    {
        var text = new StringBuilder();
        _ = text.Append(Header).Append('\n').Append(Encode(Layout)).Append('\n').Append(Encode(EndPoint)).Append('\n');
        foreach (var entry in Entries)
        {
            var payload = entry.Status == BakeStatus.Baked ? entry.Text : Encode(entry.Text);
            _ = text.Append(Encode(entry.Name)).Append(' ').Append(Encode(entry.File)).Append(' ').Append((int)entry.Status).Append(' ').Append(payload).Append('\n');
        }

        return text.ToString();
    }

    /// <summary>Encodes text as Base64 of its UTF-8, so it never holds a space or a line break.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The Base64.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static string Encode(string text) => Convert.ToBase64String(Encoding.UTF8.GetBytes(text));

    /// <summary>Decodes text <see cref="Encode"/> made.</summary>
    /// <param name="encoded">The Base64.</param>
    /// <returns>The text, or <see langword="null"/> when it is not Base64 of UTF-8.</returns>
    private static string? Decode(string encoded)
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
    private static ManifestEntry? ReadEntry(string line)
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
