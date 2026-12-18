// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Platform.Windows.Shell;

/// <summary>Runs the Windows Shell file and folder dialogs on the owning window thread.</summary>
[SupportedOSPlatform("windows")]
public static class CommonItemDialog
{
    /// <summary>Opens a modal file or folder chooser.</summary>
    /// <param name="owner">The owner window.</param>
    /// <param name="folder">The initial directory.</param>
    /// <param name="saveName">The suggested name for a save, or null for an open dialog.</param>
    /// <param name="multiple">Whether to allow several files.</param>
    /// <param name="directories">Whether to choose folders.</param>
    /// <param name="title">The dialog title.</param>
    /// <returns>The chosen paths, empty on cancellation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string[] Choose(nint owner, string folder, string? saveName, bool multiple, bool directories, string title) =>
        Choose(owner, new(folder, saveName, multiple, directories, title));

    /// <summary>Opens a modal file or folder chooser, offering the request's kinds of file.</summary>
    /// <param name="owner">The owner window.</param>
    /// <param name="request">The selection requested.</param>
    /// <returns>The chosen paths, empty on cancellation.</returns>
    public static string[] Choose(nint owner, FilePickerRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        // The Shell dialogs need a single threaded apartment, and a program's main thread is not in one unless it asks to be.
        return ApartmentThread.Run(() => ChooseInApartment(owner, request));
    }

    /// <summary>Reads the path the Shell wrote, which a Shell that succeeded may still leave empty.</summary>
    /// <param name="text">The UTF-16 text the Shell allocated, or 0.</param>
    /// <returns>The path.</returns>
    /// <exception cref="IOException">The Shell returned no path.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string PathText(nint text) => Marshal.PtrToStringUni(text) ?? throw new IOException("The Shell returned no path.");

    /// <summary>Opens the chooser on a thread in a single threaded apartment.</summary>
    /// <param name="owner">The owner window.</param>
    /// <param name="request">The selection requested.</param>
    /// <returns>The chosen paths, empty on cancellation.</returns>
    private static string[] ChooseInApartment(nint owner, FilePickerRequest request)
    {
        var (folder, saveName, multiple, directories, title) = request;

        // A save dialog names one file: Windows refuses it the options for several files or for folders.
        var opens = saveName is null;
        multiple &= opens;
        directories &= opens;
        const uint apartmentThreaded = 2;
        const int cancelled = unchecked((int)0x800704C7);
        var cls = saveName is null ? new Guid("DC1C5A9C-E88A-4DDE-A5A1-60F82A20AEF7") : new Guid("C0B4E2F3-BA21-4773-8DBA-335EC946EB8B");
        var iid = saveName is null ? new Guid("D57C7288-D4AD-4768-BE02-9D969532D960") : new Guid("84BCCD23-5FDE-4CDB-AEA4-AF64B83D78AB");
        Marshal.ThrowExceptionForHR(NativeMethods.CoInitializeEx(0, apartmentThreaded));
        try
        {
            Marshal.ThrowExceptionForHR(NativeMethods.CoCreateInstance(in cls, 0, 1, in iid, out var created));
            var dialog = ShellComObjects.Take<IFileDialog>(created);
            try
            {
                Configure(dialog, folder, saveName, multiple, directories, title);

                // Windows refuses kinds of file on a dialog that picks folders.
                using var types = FileTypes.Set(dialog, directories ? [] : request.Filters);
                var result = dialog.Show(owner);
                if (result == cancelled)
                {
                    return [];
                }

                Marshal.ThrowExceptionForHR(result);
                return multiple ? ReadMany((IFileOpenDialog)dialog) : [ReadPath(dialog.GetResult())];
            }
            finally
            {
                ShellComObjects.Release(dialog);
            }
        }
        finally
        {
            NativeMethods.CoUninitialize();
        }
    }

    /// <summary>Configures filesystem selection while keeping the Shell's validation and overwrite prompts.</summary>
    /// <param name="dialog">The dialog interface.</param>
    /// <param name="folder">The initial directory.</param>
    /// <param name="saveName">The suggested name.</param>
    /// <param name="multiple">Whether to allow several files.</param>
    /// <param name="directories">Whether to select folders.</param>
    /// <param name="title">The dialog title.</param>
    private static void Configure(IFileDialog dialog, string folder, string? saveName, bool multiple, bool directories, string title)
    {
        const uint filesystem = 0x40;
        const uint multiSelect = 0x200;
        const uint pickFolders = 0x20;
        dialog.GetOptions(out var options);
        options |= filesystem | (multiple ? multiSelect : 0) | (directories ? pickFolders : 0);
        dialog.SetOptions(options);
        dialog.SetTitle(title);
        if (saveName is not null)
        {
            dialog.SetFileName(saveName);
        }

        var iid = new Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE");
        if (NativeMethods.CreateShellItem(folder, 0, in iid, out var created) < 0)
        {
            return;
        }

        var directory = ShellComObjects.Take<IShellItem>(created);
        try
        {
            dialog.SetFolder(directory);
        }
        finally
        {
            ShellComObjects.Release(directory);
        }
    }

    /// <summary>Reads the Shell item array from a multiple selection.</summary>
    /// <param name="dialog">The open dialog.</param>
    /// <returns>The chosen paths.</returns>
    private static string[] ReadMany(IFileOpenDialog dialog)
    {
        var array = dialog.GetResults();
        try
        {
            array.GetCount(out var count);
            var paths = new string[count];
            for (uint i = 0; i < count; i++)
            {
                paths[i] = ReadPath(array.GetItemAt(i));
            }

            return paths;
        }
        finally
        {
            ShellComObjects.Release(array);
        }
    }

    /// <summary>Reads a filesystem path and releases the selected Shell item.</summary>
    /// <param name="item">The owned item.</param>
    /// <returns>The path.</returns>
    /// <exception cref="IOException">The Shell returned no path.</exception>
    private static string ReadPath(IShellItem item)
    {
        const uint filesystemPath = 0x80058000;
        nint text = 0;
        try
        {
            item.GetDisplayName(filesystemPath, out text);
            return PathText(text);
        }
        finally
        {
            Marshal.FreeCoTaskMem(text);
            ShellComObjects.Release(item);
        }
    }
}
