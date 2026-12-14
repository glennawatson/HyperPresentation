// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Hosting;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Opens the app's dialogs in a running window.</summary>
internal static class DialogGen
{
    /// <summary>The bit that lets several files be chosen.</summary>
    private const int Several = 1;

    /// <summary>The bit that chooses folders.</summary>
    private const int Folders = 2;

    /// <summary>The bit that saves.</summary>
    private const int Saves = 4;

    /// <summary>The bit that filters the files.</summary>
    private const int Filtered = 8;

    /// <summary>The names a save starts with.</summary>
    private static readonly string[] Names = ["report", "report.txt", string.Empty, ".hidden", "a b.c"];

    /// <summary>The filters offered.</summary>
    private static readonly FileFilter[] Filters = [new("Text", ["*.txt", "*.md"]), new("All", ["*"]), new("Nothing", [])];

    /// <summary>Gets the folder dialogs list, with files, folders, a hidden file and names too long for a row.</summary>
    private static Lazy<string> Folder { get; } = new(static () =>
    {
        var folder = Directory.CreateTempSubdirectory("hp-dialogs").FullName;
        for (var i = 0; i < Names.Length + Names.Length; i++)
        {
            File.WriteAllText(Path.Combine(folder, $"file{i}.txt"), "x");
            _ = Directory.CreateDirectory(Path.Combine(folder, $"folder{i}", "inner"));
        }

        File.WriteAllText(Path.Combine(folder, ".hidden"), "x");
        File.WriteAllText(Path.Combine(folder, $"{new string('w', Names.Length * Saves * Filtered)}.md"), "x");
        return folder;
    });

    /// <summary>Opens a dialog chosen by two numbers.</summary>
    /// <param name="window">The window.</param>
    /// <param name="ui">The running tree.</param>
    /// <param name="pick">Chooses the dialog.</param>
    /// <param name="other">Chooses its settings.</param>
    /// <param name="drawn">Whether the drawn dialog is asked for, whatever the window system offers.</param>
    internal static void Open(FakeWindow window, UiWindow ui, int pick, int other, bool drawn)
    {
        switch (pick % (Saves + 1))
        {
            case 0:
            {
                var buttons = (MessageButtons)(other % (Saves - 1));
                var request = new MessageRequest("Title", new string('m', other % (Saves * Filtered * Filtered)), (MessageKind)(other % Saves), buttons);
                _ = (drawn ? MessageDialogs.ShowDrawn(ui.Host, request) : MessageDialogs.Show(ui, request)).Subscribe(static _ => { });
                break;
            }

            case 1:
            {
                _ = (drawn ? ColorDialogs.ShowDrawn(ui.Host, "Colour", (uint)other) : ColorDialogs.Show(ui, "Colour", (uint)other)).Subscribe(static _ => { });
                break;
            }

            default:
            {
                var request = Request(other);
                _ = (pick % (Saves + 1)) switch
                {
                    Saves => FileDialogs.ShowDrawn(ui.Host, request).Subscribe(static _ => { }),
                    Folders => FileDialogs.Show(window, ui.Host, request).Subscribe(static _ => { }),
                    _ => FileDialogs.Show(ui, request).Subscribe(static _ => { }),
                };
                break;
            }
        }
    }

    /// <summary>Makes a file request from a number.</summary>
    /// <param name="choice">The number.</param>
    /// <returns>The request.</returns>
    private static FilePickerRequest Request(int choice)
    {
        var folder = (choice % (Filtered + 1)) switch
        {
            0 => Path.Combine(Folder.Value, "missing"),
            1 => Path.Combine(Folder.Value, "file0.txt"),
            Folders => string.Empty,
            _ => Folder.Value,
        };
        var request = new FilePickerRequest(
            folder,
            (choice & Saves) != 0 ? Names[choice % Names.Length] : null,
            (choice & Several) != 0,
            (choice & Folders) != 0,
            (choice & Filtered) != 0 ? "Choose" : string.Empty);
        return (choice & Filtered) != 0 ? request with { Filters = Filters[..(1 + (choice % Filters.Length))] } : request;
    }
}
