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
        var kept = new List<string>(Math.Min(limit, files.Count + 1));
        if (limit > 0)
        {
            kept.Add(path);
        }

        for (var i = 0; i < files.Count && kept.Count < limit; i++)
        {
            if (!string.Equals(files[i], path, comparison))
            {
                kept.Add(files[i]);
            }
        }

        return [.. kept];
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
        var kept = new List<string>(files.Count);
        for (var i = 0; i < files.Count; i++)
        {
            if (!string.Equals(files[i], path, comparison))
            {
                kept.Add(files[i]);
            }
        }

        return [.. kept];
    }
}
