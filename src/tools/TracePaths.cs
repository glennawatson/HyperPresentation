// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Scripts;

/// <summary>
/// Checks a trace path given on the command line. Traces are only read from the working folder or the audit folder under
/// <c>~/.cache/hyperpresentation</c>, where the audit scripts write them, so an argument cannot point a tool at any other folder.
/// </summary>
internal static class TracePaths
{
    /// <summary>Gets how paths compare: Windows and macOS file systems ignore case by default.</summary>
    private static StringComparison PathComparison =>
        OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;

    /// <summary>Resolves a trace file or folder and checks it lies inside an allowed folder.</summary>
    /// <param name="path">The path from the command line.</param>
    /// <returns>The full path.</returns>
    /// <exception cref="UnauthorizedAccessException">The path is outside the working folder and the audit folder.</exception>
    internal static string Resolve(string path)
    {
        var full = Path.GetFullPath(path);
        var working = WithSeparator(Environment.CurrentDirectory);
        var cache = WithSeparator(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".cache", "hyperpresentation"));
        if (full.StartsWith(working, PathComparison) || full.StartsWith(cache, PathComparison))
        {
            return full;
        }

        throw new UnauthorizedAccessException($"Traces are read only from {working} or {cache}, not {full}.");
    }

    /// <summary>Ends a folder path with a separator, so a sibling folder sharing its name as a prefix never matches.</summary>
    /// <param name="folder">The folder.</param>
    /// <returns>The full folder path with a trailing separator.</returns>
    private static string WithSeparator(string folder) =>
        Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder)) + Path.DirectorySeparatorChar;
}
