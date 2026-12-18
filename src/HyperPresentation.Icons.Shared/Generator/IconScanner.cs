// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Icons.Generator;

/// <summary>Reads a layout's icons and works out where in the file each is.</summary>
public static class IconScanner
{
    /// <summary>Reads the icons of a layout file.</summary>
    /// <param name="path">The file's path.</param>
    /// <param name="text">The file's text.</param>
    /// <returns>The scan, or <see langword="null"/> when the layout is not readable, names no class, or has no icon in it.</returns>
    public static LayoutScan? Scan(string path, string text)
    {
        if (LayoutIconReader.Read(path, text) is not { } icons || (icons.Declared.Length == 0 && icons.Used.Length == 0))
        {
            return null;
        }

        var starts = LineStarts(text);
        var declared = new Place[icons.Declared.Length];
        for (var i = 0; i < declared.Length; i++)
        {
            declared[i] = PlaceOf(path, starts, icons.Declared[i].Start, icons.Declared[i].Length);
        }

        var used = new Place[icons.Used.Length];
        for (var i = 0; i < used.Length; i++)
        {
            used[i] = PlaceOf(path, starts, icons.Used[i].Start, icons.Used[i].Length);
        }

        return new(icons, new(declared), new(used));
    }

    /// <summary>Gets the place in the text of the start of each line.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The places, the first being zero.</returns>
    private static int[] LineStarts(string text)
    {
        var starts = new List<int> { 0 };
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] == '\n')
            {
                starts.Add(i + 1);
            }
        }

        return [.. starts];
    }

    /// <summary>Makes the place of a stretch of the text.</summary>
    /// <param name="path">The file's path.</param>
    /// <param name="starts">The places of the starts of the lines.</param>
    /// <param name="start">Where the stretch starts.</param>
    /// <param name="length">How long it is.</param>
    /// <returns>The place.</returns>
    private static Place PlaceOf(string path, int[] starts, int start, int length)
    {
        var line = LineOf(starts, start);
        var endLine = LineOf(starts, start + length);
        return new(path, start, length, line, start - starts[line], endLine, start + length - starts[endLine]);
    }

    /// <summary>Finds the line a place in the text is on.</summary>
    /// <param name="starts">The places of the starts of the lines.</param>
    /// <param name="at">The place.</param>
    /// <returns>The line from zero.</returns>
    private static int LineOf(int[] starts, int at)
    {
        var line = 0;
        while (line + 1 < starts.Length && starts[line + 1] <= at)
        {
            line++;
        }

        return line;
    }
}
