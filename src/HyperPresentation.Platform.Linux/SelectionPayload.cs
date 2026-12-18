// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Text;

namespace HyperPresentation.Platform.Linux;

/// <summary>What the window offers for a selection or a drag: each kind of data it can hand over, as a MIME type with its bytes.</summary>
/// <param name="Entries">The kinds, most exact first.</param>
[DebuggerDisplay("SelectionPayload: {Entries.Length} types")]
public sealed record SelectionPayload(SelectionEntry[] Entries)
{
    /// <summary>The MIME type of a PNG picture.</summary>
    private const string PngType = "image/png";

    /// <summary>The kinds of text a selection is offered as, most exact first.</summary>
    private static readonly string[] TextTypes = ["text/plain;charset=utf-8", "UTF8_STRING", "text/plain"];

    /// <summary>Gets the MIME type of a PNG picture.</summary>
    public static string ImageType => PngType;

    /// <summary>Gets the MIME type text is asked for by.</summary>
    public static string PreferredTextType => TextTypes[0];

    /// <summary>Makes the offer of a piece of text.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The offer.</returns>
    public static SelectionPayload Text(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var bytes = Encoding.UTF8.GetBytes(text);
        var entries = new SelectionEntry[TextTypes.Length];
        for (var i = 0; i < entries.Length; i++)
        {
            entries[i] = new(TextTypes[i], bytes);
        }

        return new(entries);
    }

    /// <summary>Makes the offer of files: the list of their addresses, and their paths as text for an application that takes only text.</summary>
    /// <param name="paths">The paths of the files, which must be rooted.</param>
    /// <returns>The offer.</returns>
    public static SelectionPayload Files(string[] paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        var list = Encoding.UTF8.GetBytes(FileUris.ListOf(paths));
        var text = Encoding.UTF8.GetBytes(string.Join('\n', paths));
        return new([new(FileUris.ListType, list), new(TextTypes[0], text)]);
    }

    /// <summary>Makes the offer of a PNG picture.</summary>
    /// <param name="png">The PNG file.</param>
    /// <returns>The offer.</returns>
    public static SelectionPayload Picture(byte[] png) => new([new(PngType, png)]);

    /// <summary>Finds the bytes of one kind.</summary>
    /// <param name="type">The MIME type.</param>
    /// <returns>The bytes, or <see langword="null"/> when the offer has no such kind.</returns>
    public byte[]? Find(string? type)
    {
        foreach (var entry in Entries)
        {
            if (string.Equals(entry.Type, type, StringComparison.Ordinal))
            {
                return entry.Data;
            }
        }

        return null;
    }
}
