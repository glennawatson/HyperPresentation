// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO.Enumeration;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Hosting;

/// <summary>Resolves folders, filters and chosen paths for <see cref="FileDialogs"/>.</summary>
internal static class FileDialogPaths
{
    /// <summary>The suffix shown after a folder's name.</summary>
    private const string FolderSuffix = "/";

    /// <summary>The prefix of a simple extension glob such as <c>*.pdf</c>.</summary>
    private const string WildcardExtensionPrefix = "*.";

    /// <summary>Picks a valid starting directory: the requested one when it exists, otherwise the current directory.</summary>
    /// <param name="requested">The requested starting directory.</param>
    /// <returns>An existing directory path.</returns>
    internal static string StartFolder(string? requested) =>
        !string.IsNullOrWhiteSpace(requested) && Directory.Exists(requested) ? Path.GetFullPath(requested) : Environment.CurrentDirectory;

    /// <summary>Gets a folder's parent directory, or the folder itself at a root.</summary>
    /// <param name="folder">The directory path.</param>
    /// <returns>The parent directory, or <paramref name="folder"/> when at the root.</returns>
    internal static string ParentOrSelf(string folder) => Directory.GetParent(folder)?.FullName ?? folder;

    /// <summary>Gets the heading of a drawn file chooser when the request leaves <see cref="FilePickerRequest.Title"/> empty.</summary>
    /// <param name="request">The request.</param>
    /// <returns>The heading.</returns>
    internal static string TitleOf(FilePickerRequest request)
    {
        if (!string.IsNullOrEmpty(request.Title))
        {
            return request.Title;
        }

        if (request.Directories)
        {
            return "Choose Folder";
        }

        if (request.SaveName is not null)
        {
            return "Save File";
        }

        return request.Multiple ? "Open Files" : "Open File";
    }

    /// <summary>Gets the label of the primary accept button for a drawn file chooser.</summary>
    /// <param name="request">The request.</param>
    /// <returns>The button text.</returns>
    internal static string AcceptLabel(FilePickerRequest request)
    {
        if (request.Directories)
        {
            return "Choose";
        }

        return request.SaveName is not null ? "Save" : "Open";
    }

    /// <summary>Builds the filter choices offered by a drawn file chooser, adding an all-files choice when none is present.</summary>
    /// <param name="filters">The request's filters.</param>
    /// <returns>The effective filters; empty when no filtering was asked for.</returns>
    internal static FileFilter[] EffectiveFilters(IReadOnlyList<FileFilter> filters)
    {
        if (filters.Count == 0)
        {
            return [];
        }

        for (var i = 0; i < filters.Count; i++)
        {
            if (MatchesEverything(filters[i]))
            {
                return [.. filters];
            }
        }

        return [.. filters, new("All files", ["*"])];
    }

    /// <summary>Formats a filter for a combo box row.</summary>
    /// <param name="filter">The filter.</param>
    /// <returns>The display text.</returns>
    internal static string FormatFilter(FileFilter filter) =>
        filter.Patterns.Count == 0 ? filter.Name : $"{filter.Name} ({string.Join(", ", filter.Patterns)})";

    /// <summary>Checks whether a file name matches a filter.</summary>
    /// <param name="fileName">The file name without its directory.</param>
    /// <param name="filter">The active filter, or <see langword="null"/> to accept every file.</param>
    /// <returns><see langword="true"/> when the file matches.</returns>
    internal static bool MatchesFilter(string fileName, FileFilter? filter)
    {
        if (filter is null || filter.Patterns.Count == 0)
        {
            return true;
        }

        for (var i = 0; i < filter.Patterns.Count; i++)
        {
            var pattern = filter.Patterns[i];
            if (pattern is "*" or "*.*" || (pattern.Length > 0 && FileSystemName.MatchesSimpleExpression(pattern, fileName)))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Appends the active filter's primary extension to a save file name when none was typed.</summary>
    /// <param name="name">The typed name or path.</param>
    /// <param name="filter">The active filter, or <see langword="null"/>.</param>
    /// <returns>The name with an extension when the filter names a plain one.</returns>
    internal static string ApplySaveExtension(string name, FileFilter? filter)
    {
        if (Path.HasExtension(name) || filter is null)
        {
            return name;
        }

        for (var i = 0; i < filter.Patterns.Count; i++)
        {
            var pattern = filter.Patterns[i];
            if (!pattern.StartsWith(WildcardExtensionPrefix, StringComparison.Ordinal))
            {
                continue;
            }

            var extension = pattern[1..];
            if (extension.Length > 1 && !extension.Contains('*', StringComparison.Ordinal) && !extension.Contains('?', StringComparison.Ordinal))
            {
                return string.Concat(name, extension);
            }
        }

        return name;
    }

    /// <summary>Lists the accessible subdirectories and matching files in a directory, folders first.</summary>
    /// <param name="folder">The directory to list.</param>
    /// <param name="directoriesOnly">Whether to omit files.</param>
    /// <param name="filter">The active file filter, or <see langword="null"/>.</param>
    /// <returns>The sorted entries, or empty when the directory cannot be read.</returns>
    internal static List<FileDialogEntry> ListEntries(string folder, bool directoriesOnly, FileFilter? filter)
    {
        try
        {
            var options = new EnumerationOptions { IgnoreInaccessible = true, AttributesToSkip = FileAttributes.Hidden | FileAttributes.System };
            var directories = new List<string>(Directory.EnumerateDirectories(folder, "*", options));
            directories.Sort(StringComparer.CurrentCultureIgnoreCase);
            var entries = new List<FileDialogEntry>(directories.Count);
            for (var i = 0; i < directories.Count; i++)
            {
                var path = directories[i];
                entries.Add(new(string.Concat(Path.GetFileName(path), FolderSuffix), path, true));
            }

            if (directoriesOnly)
            {
                return entries;
            }

            AddMatchingFiles(folder, filter, options, entries);
            return entries;
        }
        catch (IOException)
        {
            return [];
        }
        catch (ArgumentException)
        {
            return [];
        }
    }

    /// <summary>Checks whether a filter already matches all file names.</summary>
    /// <param name="filter">The filter.</param>
    /// <returns><see langword="true"/> when it contains <c>*</c> or <c>*.*</c>.</returns>
    private static bool MatchesEverything(FileFilter filter)
    {
        for (var i = 0; i < filter.Patterns.Count; i++)
        {
            if (filter.Patterns[i] is "*" or "*.*")
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Appends sorted matching files from a folder to an entry list.</summary>
    /// <param name="folder">The directory.</param>
    /// <param name="filter">The active filter.</param>
    /// <param name="options">The enumeration options.</param>
    /// <param name="entries">Receives the file entries.</param>
    private static void AddMatchingFiles(string folder, FileFilter? filter, EnumerationOptions options, List<FileDialogEntry> entries)
    {
        var files = new List<string>();
        foreach (var path in Directory.EnumerateFiles(folder, "*", options))
        {
            if (MatchesFilter(Path.GetFileName(path), filter))
            {
                files.Add(path);
            }
        }

        files.Sort(static (left, right) => StringComparer.CurrentCultureIgnoreCase.Compare(Path.GetFileName(left), Path.GetFileName(right)));
        for (var i = 0; i < files.Count; i++)
        {
            var path = files[i];
            entries.Add(new(Path.GetFileName(path), path, false));
        }
    }
}
