// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using HyperPresentation.Rendering.Metal.ObjectiveC;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>Runs the AppKit open or save panel on the window thread.</summary>
[SupportedOSPlatform("macos26.0")]
public static class CocoaFilePanel
{
    /// <summary>The <c>NSModalResponseOK</c> answer of a panel the user confirmed.</summary>
    private const nint Confirmed = 1;

    /// <summary>Shows the panel and returns the selected filesystem paths.</summary>
    /// <param name="request">The selection requested.</param>
    /// <returns>The chosen paths, empty on cancellation.</returns>
    public static string[] Choose(FilePickerRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        CocoaFrameworks.Load();

        // The panels and what they return are autoreleased, so they live until this pool pops.
        using var pool = AutoreleasePoolScope.Push();
        var holds = new ObjectiveCRuntimeHolds();
        if (request.SaveName is { } name)
        {
            var save = ObjectiveCMessages.Send(CocoaFrameworks.Class("NSSavePanel"u8).AsObject, CocoaSelectors.SavePanel);
            Describe(holds, save, request);
            FoundationStrings.SendVoid(holds, save, CocoaSelectors.SetNameFieldStringValue, name);
            return ObjectiveCMessages.SendInteger(save, CocoaSelectors.RunModal) == Confirmed ? [PathOf(ObjectiveCMessages.Send(save, CocoaSelectors.Url))] : [];
        }

        var open = ObjectiveCMessages.Send(CocoaFrameworks.Class("NSOpenPanel"u8).AsObject, CocoaSelectors.OpenPanel);
        Describe(holds, open, request);
        ObjectiveCMessages.SendVoid(open, CocoaSelectors.SetCanChooseDirectories, request.Directories);
        ObjectiveCMessages.SendVoid(open, CocoaSelectors.SetCanChooseFiles, !request.Directories);
        ObjectiveCMessages.SendVoid(open, CocoaSelectors.SetAllowsMultipleSelection, request.Multiple);
        return ObjectiveCMessages.SendInteger(open, CocoaSelectors.RunModal) == Confirmed ? PathsOf(ObjectiveCMessages.Send(open, CocoaSelectors.Urls)) : [];
    }

    /// <summary>Gets the paths of the chosen files.</summary>
    /// <param name="urls">The <c>NSArray</c> of file URLs.</param>
    /// <returns>The paths.</returns>
    public static string[] PathsOf(ObjectiveCObject urls)
    {
        var paths = new string[(int)ObjectiveCMessages.SendUnsigned(urls, CocoaSelectors.Count)];
        for (var i = 0; i < paths.Length; i++)
        {
            paths[i] = PathOf(ObjectiveCMessages.Send(urls, CocoaSelectors.ObjectAtIndex, (nuint)i));
        }

        return paths;
    }

    /// <summary>Gets the extensions the filters allow, or none when any filter allows every file.</summary>
    /// <param name="filters">The filters.</param>
    /// <returns>The extensions without their dot.</returns>
    public static List<string> ExtensionsOf(IReadOnlyList<FileFilter> filters)
    {
        ArgumentNullException.ThrowIfNull(filters);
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
    /// <param name="url">The <c>NSURL</c>, or none.</param>
    /// <returns>The path.</returns>
    /// <exception cref="IOException">The panel returned no path.</exception>
    public static string PathOf(ObjectiveCObject url)
    {
        var path = url.IsNone ? ObjectiveCObject.None : ObjectiveCMessages.Send(url, CocoaSelectors.Path);
        return path.IsNone ? throw new IOException("The file panel returned no path.") : FoundationStrings.Read(path);
    }

    /// <summary>Sets what the open and save panels share: the folder, the title and the allowed extensions.</summary>
    /// <param name="holds">Gives back the strings made for the calls.</param>
    /// <param name="panel">The panel.</param>
    /// <param name="request">The selection requested.</param>
    private static void Describe(ObjectiveCRuntimeHolds holds, ObjectiveCObject panel, FilePickerRequest request)
    {
        using (var folder = FoundationStrings.Create(holds, request.Folder))
        {
            var url = new ObjectiveCObject(NativeMethods.SendObjectBoolean(
                CocoaFrameworks.Class("NSURL"u8).ToPointer(),
                CocoaSelectors.FileUrlWithPath.ToPointer(),
                ObjectiveCReference.ObjectOf(folder).ToPointer(),
                1));
            ObjectiveCMessages.SendVoid(panel, CocoaSelectors.SetDirectoryUrl, url);
        }

        FoundationStrings.SendVoid(holds, panel, CocoaSelectors.SetTitle, request.Title);
        var extensions = ExtensionsOf(request.Filters);
        if (extensions.Count == 0)
        {
            return;
        }

        var contentType = CocoaFrameworks.Class("UTType"u8).AsObject;
        List<nint> types = [with(extensions.Count)];
        foreach (var extension in extensions)
        {
            // An extension the system has no type for is skipped: the panel cannot filter by it.
            var type = FoundationStrings.Send(holds, contentType, CocoaSelectors.TypeWithFilenameExtension, extension);
            if (!type.IsNone)
            {
                types.Add(type.ToPointer());
            }
        }

        ObjectiveCMessages.SendVoid(panel, CocoaSelectors.SetAllowedContentTypes, CocoaArrays.Of(CollectionsMarshal.AsSpan(types)));
    }
}
