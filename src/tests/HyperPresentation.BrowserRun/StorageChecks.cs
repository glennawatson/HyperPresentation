// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Text;
using HyperPresentation.Platform.Browser;

namespace HyperPresentation.BrowserRun;

/// <summary>Checks, in a real page, that a file the program writes is kept by the browser and read back when the storage is opened again.</summary>
internal static class StorageChecks
{
    /// <summary>The kept name of the file the check writes.</summary>
    private const string Name = "browser-run/note.txt";

    /// <summary>
    /// Writes a file, has the page ask what changed as it does when it is hidden, and opens the browser's storage afresh, as a
    /// reload does. The file must be there with what was written, and gone after it is deleted.
    /// </summary>
    /// <returns>A task that completes when the check is done.</returns>
    internal static async Task KeepsFilesAsync()
    {
        var root = Path.Combine(Path.GetTempPath(), "hyperpresentation-browser-run-storage");
        var page = (PageStorage)await PageStorage.OpenAsync(CancellationToken.None);
        Expect.That(page.Keeps, "The browser should give the page a private file system to keep files in.");
        _ = BrowserStorage.Start(page, root);

        // The text differs each run, so a file left by an earlier run cannot pass for this one's.
        var text = $"written {TimeProvider.System.GetUtcNow().Ticks.ToString(CultureInfo.InvariantCulture)}";
        var file = BrowserStorage.PathOf(root, Name)!;
        _ = Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        await File.WriteAllTextAsync(file, text, CancellationToken.None);
        page.Ask();
        var failed = await page.SettleAsync();
        Expect.That(failed == 0, $"{failed} writes to the browser's storage failed.");

        var reopened = await PageStorage.OpenAsync(CancellationToken.None);
        var kept = Find(reopened);
        Expect.That(kept == text, $"The storage opened again should hold what was written, but holds: {kept ?? "no such file"}");

        File.Delete(file);
        page.Ask();
        failed = await page.SettleAsync();
        Expect.That(failed == 0, $"{failed} deletes from the browser's storage failed.");
        var emptied = Find(await PageStorage.OpenAsync(CancellationToken.None));
        Expect.That(emptied is null, "A deleted file should not be kept.");
    }

    /// <summary>Saves a file as an app does: asks for a place, writes there, and finds the page handed the file to the person.</summary>
    /// <returns>A task that completes when the file was handed over.</returns>
    internal static async Task SavesFilesAsync()
    {
        const string Canvas = "saves-files";
        const int Side = 8;
        const int MostLooks = 400;
        byte[] written = [0x48, 0x50, 0x00, 0xFF];
        PageMethods.WatchDownloads();
        PageMethods.AddCanvas(Canvas, Side, Side);
        using var canvas = PageCanvas.Attach(Canvas);
        var folder = Path.Combine(Path.GetTempPath(), "hyperpresentation-browser-run-saves");
        var path = Path.Combine(folder, "report.bin");
        _ = Directory.CreateDirectory(folder);
        await File.WriteAllBytesAsync(path, written, CancellationToken.None);

        var sent = await BrowserFilePicker.SendWhenWrittenAsync(canvas, path, TimeSpan.FromMilliseconds(Side), MostLooks, TimeProvider.System, CancellationToken.None);
        var handed = await PageMethods.LastDownloadAsync();

        Expect.That(sent, "The written file should be handed to the person.");
        Expect.That(handed == "report.bin 485000ff", $"The page should hand over the file as written, but handed over: {handed}");
        Expect.That(!File.Exists(path), "The file should be removed once it is handed over.");
    }

    /// <summary>Reads the check's file from a storage that was just opened.</summary>
    /// <param name="storage">The storage.</param>
    /// <returns>The file's text, or <see langword="null"/> when the storage has no such file.</returns>
    private static string? Find(IPageStorage storage)
    {
        for (var index = 0; index < storage.Count; index++)
        {
            if (storage.NameOf(index) != Name)
            {
                continue;
            }

            var bytes = new byte[storage.SizeOf(index)];
            storage.Read(index, bytes);
            return Encoding.UTF8.GetString(bytes);
        }

        return null;
    }
}
