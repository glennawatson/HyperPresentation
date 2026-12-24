// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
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

    /// <summary>The most times a file being saved is looked at before the save is given up: two minutes of looks.</summary>
    private const int MostLooks = 480;

    /// <summary>The characters a file name ending may hold after its first dot.</summary>
    private static readonly SearchValues<char> EndingCharacters =
        SearchValues.Create("abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789.-_+");

    /// <summary>How long a file being saved has to stay as it is before it is taken as written.</summary>
    private static readonly TimeSpan Quiet = TimeSpan.FromMilliseconds(250);

    /// <summary>Asks the person for files to open, or gives the app a file to save into.</summary>
    /// <param name="canvas">The canvas of the window that asks.</param>
    /// <param name="request">The selection requested.</param>
    /// <param name="folder">The folder the picked files are copied into, and files being saved are written in.</param>
    /// <returns>
    /// The paths of the copies, empty on cancellation. For a save, the one path the app writes its file to: a page cannot write
    /// where the person chooses, so the file is handed to them as a download once the app has written it, and the browser puts it
    /// where its own settings say. <see langword="null"/> for a folder, which no browser's chooser gives every browser's pages:
    /// the app then shows its own chooser.
    /// </returns>
    public static IObservable<string[]>? Pick(IBrowserCanvas canvas, FilePickerRequest request, string folder)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(folder);
        if (request.Directories)
        {
            return null;
        }

        return request.SaveName is { } name
            ? new FromAsyncSignal<string[]>(_ => Task.FromResult(Save(canvas, name, folder)))
            : new FromAsyncSignal<string[]>(token => PickAndKeepAsync(canvas, request, folder, token));
    }

    /// <summary>
    /// Waits for the app to write a file it is saving, then hands it to the person as a download and removes it. The file is
    /// taken as written once it is there and two looks in a row find it the same.
    /// </summary>
    /// <param name="canvas">The canvas of the window that saves.</param>
    /// <param name="path">The file the app writes.</param>
    /// <param name="quiet">The time between looks.</param>
    /// <param name="mostLooks">The looks after which the save is given up.</param>
    /// <param name="time">The clock the looks are timed by.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns><see langword="true"/> when the file was handed over; <see langword="false"/> when it was never written, or could not be read.</returns>
    public static async Task<bool> SendWhenWrittenAsync(IBrowserCanvas canvas, string path, TimeSpan quiet, int mostLooks, TimeProvider time, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(time);
        using var timer = new PeriodicTimer(quiet, time);
        var last = (Length: -1L, Written: default(DateTime));
        for (var look = 0; look < mostLooks && await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false); look++)
        {
            var file = new FileInfo(path);
            var seen = file.Exists ? (file.Length, Written: file.LastWriteTimeUtc) : (Length: -1L, Written: default);
            if (seen.Length >= 0 && seen == last)
            {
                return await SendAsync(canvas, path, cancellationToken).ConfigureAwait(false);
            }

            last = seen;
        }

        return false;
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
                if (!IsEnding(ending))
                {
                    // A kind that takes any file makes the whole chooser take any file, and so does one the list cannot hold.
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

    /// <summary>
    /// Determines whether text is a file name ending a browser's list of endings can hold: a dot, then letters, digits, dots,
    /// hyphens, underscores and plus signs. The list is split at its commas, so an ending with one would read as two.
    /// </summary>
    /// <param name="ending">The text.</param>
    /// <returns><see langword="true"/> for an ending the list can hold.</returns>
    public static bool IsEnding(ReadOnlySpan<char> ending) =>
        ending.Length > 1 && ending[0] == '.' && !ending[1..].ContainsAnyExcept(EndingCharacters);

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
            paths[index] = OwnPathOf(files[index].Name, folder);
            await File.WriteAllBytesAsync(paths[index], files[index].Bytes, cancellationToken).ConfigureAwait(false);
        }

        return paths;
    }

    /// <summary>
    /// Copies files into a folder at once, each in a folder of its own. It is for files the program already holds in memory, as
    /// dropped files are, where the copy is to memory too and there is nothing to wait for.
    /// </summary>
    /// <param name="files">The files.</param>
    /// <param name="folder">The folder.</param>
    /// <returns>The paths of the copies, in the order given.</returns>
    public static string[] Keep(BrowserFile[] files, string folder)
    {
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(folder);
        var paths = new string[files.Length];
        for (var index = 0; index < files.Length; index++)
        {
            paths[index] = OwnPathOf(files[index].Name, folder);
            File.WriteAllBytes(paths[index], files[index].Bytes);
        }

        return paths;
    }

    /// <summary>Makes a folder of its own for a file and gives the file's path in it, so two files with one name both keep it.</summary>
    /// <param name="name">The file's name.</param>
    /// <param name="folder">The folder the file's own folder is made in.</param>
    /// <returns>The path.</returns>
    private static string OwnPathOf(string name, string folder)
    {
        // A name is only ever a name here, whatever the page or the app was told it is.
        var file = Path.GetFileName(name);
        var own = Path.Combine(folder, Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture));
        _ = Directory.CreateDirectory(own);
        return Path.Combine(own, file.Length == 0 ? "file" : file);
    }

    /// <summary>Makes the place a file being saved is written to, and starts waiting for the app to write it.</summary>
    /// <param name="canvas">The canvas of the window that saves.</param>
    /// <param name="name">The name the file is saved under.</param>
    /// <param name="folder">The folder the file is written in.</param>
    /// <returns>The one path the app writes to.</returns>
    private static string[] Save(IBrowserCanvas canvas, string name, string folder)
    {
        var path = OwnPathOf(name, folder);

        // The app writes after it is given the path, so the wait runs on after this returns. It ends by itself: it hands the
        // file over, or gives up after its last look.
        _ = SendWhenWrittenAsync(canvas, path, Quiet, MostLooks, TimeProvider.System, CancellationToken.None);
        return [path];
    }

    /// <summary>Hands a written file to the person and removes it and the folder made for it.</summary>
    /// <param name="canvas">The canvas of the window that saves.</param>
    /// <param name="path">The file.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns><see langword="true"/> when the file was handed over; <see langword="false"/> when it could not be read.</returns>
    private static async Task<bool> SendAsync(IBrowserCanvas canvas, string path, CancellationToken cancellationToken)
    {
        try
        {
            var bytes = await File.ReadAllBytesAsync(path, cancellationToken).ConfigureAwait(false);
            canvas.Download(Path.GetFileName(path), bytes);
            File.Delete(path);
            return true;
        }
        catch (IOException)
        {
            // The app took the file away between the look and the read, so there is nothing to hand over.
            return false;
        }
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
