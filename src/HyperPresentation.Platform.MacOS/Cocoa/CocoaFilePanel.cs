// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using AppKit;
using Foundation;
using HyperPresentation.Windowing.Windows;
using UniformTypeIdentifiers;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>Runs the AppKit open or save panel on the window thread.</summary>
internal static class CocoaFilePanel
{
    /// <summary>Shows the panel and returns the selected filesystem paths.</summary>
    /// <param name="request">The selection requested.</param>
    /// <returns>The chosen paths, empty on cancellation.</returns>
    internal static string[] Choose(FilePickerRequest request)
    {
        if (request.SaveName is { } name)
        {
            using var save = NSSavePanel.SavePanel;
            Describe(save, request);
            save.NameFieldStringValue = name;
            return save.RunModal() == (nint)NSModalResponse.OK ? [PathOf(save.Url)] : [];
        }

        using var open = NSOpenPanel.OpenPanel;
        Describe(open, request);
        open.CanChooseDirectories = request.Directories;
        open.CanChooseFiles = !request.Directories;
        open.AllowsMultipleSelection = request.Multiple;
        return open.RunModal() == (nint)NSModalResponse.OK ? PathsOf(open.Urls) : [];
    }

    /// <summary>Gets the paths of the chosen files.</summary>
    /// <param name="urls">The file URLs.</param>
    /// <returns>The paths.</returns>
    internal static string[] PathsOf(NSUrl[] urls)
    {
        var paths = new string[urls.Length];
        for (var i = 0; i < paths.Length; i++)
        {
            paths[i] = PathOf(urls[i]);
        }

        return paths;
    }

    /// <summary>Gets the extensions the filters allow, or none when any filter allows every file.</summary>
    /// <param name="filters">The filters.</param>
    /// <returns>The extensions without their dot.</returns>
    internal static List<string> ExtensionsOf(IReadOnlyList<FileFilter> filters)
    {
        List<string> extensions = [];
        foreach (var filter in filters)
        {
            foreach (var pattern in filter.Patterns)
            {
                var dot = pattern.LastIndexOf('.');
                if (dot < 0 || dot == pattern.Length - 1 || pattern.EndsWith(".*", StringComparison.Ordinal))
                {
                    return [];
                }

                extensions.Add(pattern[(dot + 1)..]);
            }
        }

        return extensions;
    }

    /// <summary>Gets the filesystem path of a file URL.</summary>
    /// <param name="url">The URL.</param>
    /// <returns>The path.</returns>
    /// <exception cref="IOException">The panel returned no path.</exception>
    internal static string PathOf(NSUrl? url) => url?.Path ?? throw new IOException("The file panel returned no path.");

    /// <summary>Sets what the open and save panels share: the folder, the title and the allowed extensions.</summary>
    /// <param name="panel">The panel.</param>
    /// <param name="request">The selection requested.</param>
    private static void Describe(NSSavePanel panel, FilePickerRequest request)
    {
        panel.DirectoryUrl = NSUrl.CreateFileUrl(request.Folder, isDir: true, relativeToUrl: null);
        panel.Title = request.Title;
        var extensions = ExtensionsOf(request.Filters);
        if (extensions.Count == 0)
        {
            return;
        }

        List<UTType> types = [];
        foreach (var extension in extensions)
        {
            // An extension the system has no type for is skipped: the panel cannot filter by it.
            if (UTType.CreateFromExtension(extension) is { } type)
            {
                types.Add(type);
            }
        }

        panel.AllowedContentTypes = [.. types];
    }
}
