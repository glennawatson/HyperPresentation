// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.IO.Compression;

namespace HyperPresentation.Text;

/// <summary>
/// The faces HyperPresentation.Text carries, so text draws the same with no fonts installed: Arimo, Tinos and Cousine, each regular,
/// bold, italic and bold italic. A face is unpacked the first time this set is asked for it and kept as long as the set is, so text
/// runs that share one set read each face once.
/// </summary>
[DebuggerDisplay("BundledFaces: {_opened.Length} faces")]
public sealed class BundledFaces
{
    /// <summary>The prefix of the faces' resource names.</summary>
    private const string ResourcePrefix = "HyperPresentation.Text.Faces.";

    /// <summary>The styles of one family: regular, bold, italic, bold italic.</summary>
    private const int Styles = 4;

    /// <summary>The style index of bold.</summary>
    private const int BoldStyle = 1;

    /// <summary>The style index of italic.</summary>
    private const int ItalicStyle = 2;

    /// <summary>The faces opened so far, a slot per family and style.</summary>
    private readonly Lazy<FontFace?>[] _opened = CreateSlots();

    /// <summary>Gets the families, in the order of <see cref="TextFamily"/>.</summary>
    private static string[] Families { get; } = ["Arimo", "Tinos", "Cousine"];

    /// <summary>Gets the style suffixes, in style index order.</summary>
    private static string[] Suffixes { get; } = ["Regular", "Bold", "Italic", "BoldItalic"];

    /// <summary>Gets a bundled face, opening it the first time it is asked for.</summary>
    /// <param name="family">The family.</param>
    /// <param name="bold">Whether bold is wanted.</param>
    /// <param name="italic">Whether italic is wanted.</param>
    /// <returns>The face, or <see langword="null"/> when it could not be read.</returns>
    public FontFace? Get(TextFamily family, bool bold, bool italic)
    {
        var index = ((int)family * Styles) + (bold ? BoldStyle : 0) + (italic ? ItalicStyle : 0);
        return (uint)index < (uint)_opened.Length ? _opened[index].Value : null;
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

    /// <summary>Opens the face a compressed font resource of this assembly holds.</summary>
    /// <param name="name">The resource's name.</param>
    /// <returns>The face, or <see langword="null"/> when there is no such resource or it is not a font.</returns>
    internal static FontFace? OpenResource(string name) => Unpack(name) is { } file ? FontFace.Open(file, 0) : null;

    /// <summary>Makes the lazy slot of every family and style.</summary>
    /// <returns>The slots.</returns>
    private static Lazy<FontFace?>[] CreateSlots()
    {
        var slots = new Lazy<FontFace?>[Families.Length * Styles];
        for (var i = 0; i < slots.Length; i++)
        {
            var name = $"{ResourcePrefix}{Families[i / Styles]}-{Suffixes[i % Styles]}.ttf.z";
            slots[i] = new(() => OpenResource(name), LazyThreadSafetyMode.ExecutionAndPublication);
        }

        return slots;
    }
}
