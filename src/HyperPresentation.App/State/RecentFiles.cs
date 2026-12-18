// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.App.State;

/// <summary>Keeps a list of the files opened, the newest first, with each file once.</summary>
public static class RecentFiles
{
    /// <summary>Puts a file at the front of the list.</summary>
    /// <param name="files">The list.</param>
    /// <param name="path">The file opened.</param>
    /// <param name="limit">The most files kept.</param>
    /// <param name="comparison">How the system's file names compare: the platform's <c>PathComparison</c>.</param>
    /// <returns>The new list.</returns>
    public static string[] Add(IReadOnlyList<string> files, string path, int limit, StringComparison comparison)
    {
        ArgumentNullException.ThrowIfNull(files);
        ArgumentException.ThrowIfNullOrEmpty(path);
        ArgumentOutOfRangeException.ThrowIfNegative(limit);
        if (limit == 0)
        {
            return [];
        }

        var kept = new string[Math.Min(limit, CountOthers(files, path, comparison) + 1)];
        kept[0] = path;
        CopyOthers(files, path, comparison, kept, 1);
        return kept;
    }

    /// <summary>Takes a file off the list, as when it is gone.</summary>
    /// <param name="files">The list.</param>
    /// <param name="path">The file.</param>
    /// <param name="comparison">How the system's file names compare: the platform's <c>PathComparison</c>.</param>
    /// <returns>The new list.</returns>
    public static string[] Remove(IReadOnlyList<string> files, string path, StringComparison comparison)
    {
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(path);
        var kept = new string[CountOthers(files, path, comparison)];
        CopyOthers(files, path, comparison, kept, 0);
        return kept;
    }

    /// <summary>Counts the files that are not the one named.</summary>
    /// <param name="files">The list.</param>
    /// <param name="path">The file.</param>
    /// <param name="comparison">How the system's file names compare.</param>
    /// <returns>The count.</returns>
    private static int CountOthers(IReadOnlyList<string> files, string path, StringComparison comparison)
    {
        var others = 0;
        for (var i = 0; i < files.Count; i++)
        {
            if (!string.Equals(files[i], path, comparison))
            {
                others++;
            }
        }

        return others;
    }

    /// <summary>Copies the files that are not the one named, in order, until the room is full.</summary>
    /// <param name="files">The list.</param>
    /// <param name="path">The file.</param>
    /// <param name="comparison">How the system's file names compare.</param>
    /// <param name="kept">The room the files are copied to.</param>
    /// <param name="next">The first place in the room to fill.</param>
    private static void CopyOthers(IReadOnlyList<string> files, string path, StringComparison comparison, string[] kept, int next)
    {
        for (var i = 0; i < files.Count && next < kept.Length; i++)
        {
            if (string.Equals(files[i], path, comparison))
            {
                continue;
            }

            kept[next] = files[i];
            next++;
        }
    }
}
