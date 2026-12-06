// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO.Compression;

namespace HyperPresentation.Text;

/// <summary>
/// The faces HyperPresentation.Text carries, so text draws the same with no fonts installed: Arimo, Tinos and Cousine, each regular,
/// bold, italic and bold italic. A face is unpacked the first time it is asked for and kept for the life of the process.
/// </summary>
public static class BundledFaces
{
    /// <summary>The prefix of the faces' resource names.</summary>
    private const string ResourcePrefix = "HyperPresentation.Text.Faces.";

    /// <summary>The styles of one family: regular, bold, italic, bold italic.</summary>
    private const int Styles = 4;

    /// <summary>The style index of bold.</summary>
    private const int BoldStyle = 1;

    /// <summary>The style index of italic.</summary>
    private const int ItalicStyle = 2;

    /// <summary>Gets the families, in the order of <see cref="TextFamily"/>.</summary>
    private static string[] Families { get; } = ["Arimo", "Tinos", "Cousine"];

    /// <summary>Gets the style suffixes, in style index order.</summary>
    private static string[] Suffixes { get; } = ["Regular", "Bold", "Italic", "BoldItalic"];

    /// <summary>Gets the faces opened so far, a slot per family and style.</summary>
    private static Lazy<FontFace?>[] Opened { get; } = CreateSlots();

    /// <summary>Gets a bundled face.</summary>
    /// <param name="family">The family.</param>
    /// <param name="bold">Whether bold is wanted.</param>
    /// <param name="italic">Whether italic is wanted.</param>
    /// <returns>The face, or <see langword="null"/> when it could not be read.</returns>
    public static FontFace? Get(TextFamily family, bool bold, bool italic)
    {
        var index = ((int)family * Styles) + (bold ? BoldStyle : 0) + (italic ? ItalicStyle : 0);
        return (uint)index < (uint)Opened.Length ? Opened[index].Value : null;
    }

    /// <summary>Unpacks a compressed font resource of this assembly.</summary>
    /// <param name="name">The resource's name.</param>
    /// <returns>The font file, or <see langword="null"/> when there is no such resource.</returns>
    internal static byte[]? Unpack(string name)
    {
        using var packed = typeof(BundledFaces).Assembly.GetManifestResourceStream(name);
        if (packed is null)
        {
            return null;
        }

        using var zlib = new ZLibStream(packed, CompressionMode.Decompress);
        using var output = new MemoryStream();
        zlib.CopyTo(output);
        return output.ToArray();
    }

    /// <summary>Makes the lazy slot of every family and style.</summary>
    /// <returns>The slots.</returns>
    private static Lazy<FontFace?>[] CreateSlots()
    {
        var slots = new Lazy<FontFace?>[Families.Length * Styles];
        for (var i = 0; i < slots.Length; i++)
        {
            var name = $"{ResourcePrefix}{Families[i / Styles]}-{Suffixes[i % Styles]}.ttf.z";
            slots[i] = new(() => Unpack(name) is { } file ? FontFace.Open(file, 0) : null, LazyThreadSafetyMode.ExecutionAndPublication);
        }

        return slots;
    }
}
