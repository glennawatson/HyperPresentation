// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using HyperPresentation.Text.Fonts;

namespace HyperPresentation.Text;

/// <summary>Finds the installed fonts and picks one for a character.</summary>
internal static class InstalledFontFiles
{
    /// <summary>The largest font file read, in bytes.</summary>
    private const long LargestFile = 64L << 20;

    /// <summary>The most faces of one font collection tried.</summary>
    private const int FacesPerFile = 4;

    /// <summary>The score of a font with no preferred name, before style penalties.</summary>
    private const int PlainScore = 100;

    /// <summary>The score added for each style word in a name, so the regular face of a family is read before its bold or condensed ones.</summary>
    private const int StylePenalty = 30;

    /// <summary>The file endings of the font formats the library reads.</summary>
    private static readonly string[] Endings = [".ttf", ".otf", ".ttc", ".otc"];

    /// <summary>Parts of font file names that cover many scripts, the broadest first. Fonts named so are read before the rest.</summary>
    private static readonly string[] Preferred =
    [
        "NotoSansCJK", "NotoSans", "DejaVuSans", "msyh", "meiryo", "YuGoth", "malgun", "segoeui", "Nirmala", "seguisym", "PingFang",
        "Hiragino", "AppleSDGothic", "Arial Unicode", "GeezaPro", "Kohinoor", "Thonburi", "Noto", "Droid", "WenQuanYi", "wqy", "unifont", "FreeSans",
    ];

    /// <summary>Words in a font file name that mark a face other than the regular one.</summary>
    private static readonly string[] StyleWords =
    [
        "Bold", "Italic", "Oblique", "Light", "Thin", "Black", "Heavy", "Medium", "Condensed", "Narrow", "Mono", "Serif", "Display",
    ];

    /// <summary>Lists the font files in some folders, likeliest first.</summary>
    /// <param name="folders">The folders, which may not all exist.</param>
    /// <returns>The files.</returns>
    internal static string[] ListFiles(string[] folders)
    {
        var options = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true };
        var files = new List<string>();
        foreach (var folder in folders)
        {
            if (!Directory.Exists(folder))
            {
                continue;
            }

            foreach (var file in Directory.EnumerateFiles(folder, "*", options))
            {
                if (!Array.Exists(Endings, ending => file.EndsWith(ending, StringComparison.OrdinalIgnoreCase)))
                {
                    continue;
                }

                files.Add(file);
            }
        }

        string[] sorted = [.. files];
        var scores = Array.ConvertAll(sorted, Score);
        Array.Sort(scores, sorted);
        return sorted;
    }

    /// <summary>
    /// Opens the first face of a font file that has a character. Whether a face has it is read from the file's directory and
    /// 'cmap' table, so the whole file is read only for the face that is kept.
    /// </summary>
    /// <param name="path">The font file.</param>
    /// <param name="rune">The character.</param>
    /// <returns>The face, or <see langword="null"/> when the file cannot be read or no face tried has the character.</returns>
    internal static FontFace? OpenFor(string path, Rune rune)
    {
        try
        {
            using var file = File.OpenHandle(path, FileMode.Open, FileAccess.Read, FileShare.Read, FileOptions.RandomAccess);
            var length = RandomAccess.GetLength(file);
            var face = length > LargestFile ? -1 : SfntFileCmap.FaceWith(file, rune, FacesPerFile);
            if (face < 0)
            {
                return null;
            }

            var bytes = new byte[length];
            return SfntFileCmap.Read(file, bytes, 0) == bytes.Length && FontFace.Open(bytes, face) is { } font && font.Has(rune) ? font : null;
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>Scores a font file by its name: fonts known to cover many scripts first, and regular faces before styled ones.</summary>
    /// <param name="path">The font file.</param>
    /// <returns>The score, lower for a likelier font.</returns>
    private static int Score(string path)
    {
        var name = Path.GetFileNameWithoutExtension(path);
        var preferred = Array.FindIndex(Preferred, part => name.Contains(part, StringComparison.OrdinalIgnoreCase));
        var score = preferred >= 0 ? preferred : PlainScore;
        foreach (var word in StyleWords)
        {
            if (name.Contains(word, StringComparison.OrdinalIgnoreCase))
            {
                score += StylePenalty;
            }
        }

        return score;
    }
}
