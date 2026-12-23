// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives.Advanced;

namespace HyperPresentation.Platform.Browser;

/// <summary>
/// Opens files through the browser's chooser. A page is never told where a file is, so each file picked is copied into a folder of
/// the program's own, and the copy's path is what the app is given.
/// </summary>
public static class BrowserFilePicker
{
    /// <summary>What a pattern that names a kind of file starts with.</summary>
    private const string AnyName = "*.";

    /// <summary>Asks the person for files to open.</summary>
    /// <param name="canvas">The canvas of the window that asks.</param>
    /// <param name="request">The selection requested.</param>
    /// <param name="folder">The folder the picked files are copied into.</param>
    /// <returns>
    /// The paths of the copies, empty on cancellation, or <see langword="null"/> for a request a browser cannot meet with its
    /// chooser: a place to save to, or a folder. The app then shows its own chooser.
    /// </returns>
    public static IObservable<string[]>? Pick(IBrowserCanvas canvas, FilePickerRequest request, string folder)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(folder);
        return request.SaveName is not null || request.Directories
            ? null
            : new FromAsyncSignal<string[]>(token => PickAndKeepAsync(canvas, request, folder, token));
    }

    /// <summary>Writes the kinds of file a chooser offers as the browser's <c>accept</c> list.</summary>
    /// <param name="filters">The kinds of file.</param>
    /// <returns>The file name endings with commas between, or empty to offer every file.</returns>
    public static string AcceptOf(IReadOnlyList<FileFilter> filters)
    {
        ArgumentNullException.ThrowIfNull(filters);
        var endings = new List<string>();
        foreach (var filter in filters)
        {
            foreach (var pattern in filter.Patterns)
            {
                var ending = pattern.StartsWith(AnyName, StringComparison.Ordinal) ? pattern[1..] : string.Empty;
                if (ending.Length <= 1 || ending.Contains('*', StringComparison.Ordinal))
                {
                    // A kind that takes any file makes the whole chooser take any file.
                    return string.Empty;
                }

                if (!endings.Contains(ending))
                {
                    endings.Add(ending);
                }
            }
        }

        return string.Join(',', endings);
    }

    /// <summary>Copies picked files into a folder, each in a folder of its own so that two files with one name both keep it.</summary>
    /// <param name="files">The files.</param>
    /// <param name="folder">The folder.</param>
    /// <param name="cancellationToken">Cancels the copying.</param>
    /// <returns>The paths of the copies, in the order picked.</returns>
    public static async Task<string[]> KeepAsync(BrowserFile[] files, string folder, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(folder);
        var paths = new string[files.Length];
        for (var index = 0; index < files.Length; index++)
        {
            // A name is only ever a name here, whatever the page was told it is.
            var name = Path.GetFileName(files[index].Name);
            var own = Path.Combine(folder, Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture));
            _ = Directory.CreateDirectory(own);
            paths[index] = Path.Combine(own, name.Length == 0 ? "file" : name);
            await File.WriteAllBytesAsync(paths[index], files[index].Bytes, cancellationToken).ConfigureAwait(false);
        }

        return paths;
    }

    /// <summary>Opens the chooser and copies what the person picks.</summary>
    /// <param name="canvas">The canvas of the window that asks.</param>
    /// <param name="request">The selection requested.</param>
    /// <param name="folder">The folder the picked files are copied into.</param>
    /// <param name="cancellationToken">Cancels the pick.</param>
    /// <returns>The paths of the copies.</returns>
    private static async Task<string[]> PickAndKeepAsync(IBrowserCanvas canvas, FilePickerRequest request, string folder, CancellationToken cancellationToken)
    {
        var files = await canvas.PickFilesAsync(request.Multiple, AcceptOf(request.Filters), cancellationToken).ConfigureAwait(false);
        return await KeepAsync(files, folder, cancellationToken).ConfigureAwait(false);
    }
}
