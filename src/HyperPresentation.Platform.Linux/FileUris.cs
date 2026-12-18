// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;

namespace HyperPresentation.Platform.Linux;

/// <summary>Reads the list of file addresses a file manager hands over when files are dropped, whichever window system it drops them through.</summary>
public static class FileUris
{
    /// <summary>The type that lists files as addresses.</summary>
    public static readonly string ListType = "text/uri-list";

    /// <summary>The scheme of a dropped file's address.</summary>
    private const string FileScheme = "file://";

    /// <summary>Writes the addresses of files, one on each line, each line ending with a carriage return and a line feed as the list format asks.</summary>
    /// <param name="paths">The paths of the files, which must be rooted.</param>
    /// <returns>The list.</returns>
    /// <remarks>Source: RFC 2483 section 5, the <c>text/uri-list</c> type.</remarks>
    public static string ListOf(string[] paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        var list = new StringBuilder();
        foreach (var path in paths)
        {
            var segments = path.Split('/');
            for (var i = 0; i < segments.Length; i++)
            {
                segments[i] = Uri.EscapeDataString(segments[i]);
            }

            _ = list.Append(FileScheme).AppendJoin('/', segments).Append("\r\n");
        }

        return list.ToString();
    }

    /// <summary>Turns a list of addresses, one on each line, into the paths of the files it names. Anything that is not a file is left out.</summary>
    /// <param name="text">The list.</param>
    /// <returns>The paths.</returns>
    public static string[] PathsOf(string text)
    {
        var paths = new List<string>();
        foreach (var line in text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            if (line.StartsWith(FileScheme, StringComparison.OrdinalIgnoreCase) && Uri.TryCreate(line.Trim(), UriKind.Absolute, out var address) && address.IsFile)
            {
                paths.Add(address.LocalPath);
            }
        }

        return [.. paths];
    }
}
