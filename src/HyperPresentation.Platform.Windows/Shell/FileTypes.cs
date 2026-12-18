// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Platform.Windows.Shell;

/// <summary>
/// The kinds of file a common item dialog offers, as the COMDLG_FILTERSPEC array IFileDialog.SetFileTypes takes. The dialog reads
/// the strings while it is open, so they are kept until this is disposed.
/// </summary>
[SupportedOSPlatform("windows")]
[DebuggerDisplay("FileTypes: {_held.Count} native strings held")]
public sealed class FileTypes : IDisposable
{
    /// <summary>The pointers in each COMDLG_FILTERSPEC: the name and the patterns.</summary>
    private const int SpecSize = 2;

    /// <summary>The native strings, freed on disposal.</summary>
    private readonly List<nint> _held = [];

    /// <inheritdoc/>
    public void Dispose()
    {
        foreach (var held in _held)
        {
            Marshal.FreeHGlobal(held);
        }

        _held.Clear();
    }

    /// <summary>Gives a dialog the kinds of file it offers.</summary>
    /// <param name="dialog">The dialog.</param>
    /// <param name="filters">The kinds of file; empty offers every file.</param>
    /// <returns>What holds the strings until the dialog closes.</returns>
    internal static FileTypes Set(IFileDialog dialog, IReadOnlyList<FileFilter> filters)
    {
        var types = new FileTypes();
        if (filters.Count == 0)
        {
            return types;
        }

        // Each COMDLG_FILTERSPEC is a name and a pattern list such as "*.pdf;*.xps".
        var specs = new nint[filters.Count * SpecSize];
        for (var i = 0; i < filters.Count; i++)
        {
            specs[i * SpecSize] = types.Hold(filters[i].Name);
            specs[(i * SpecSize) + 1] = types.Hold(string.Join(';', filters[i].Patterns));
        }

        dialog.SetFileTypes((uint)filters.Count, specs);
        return types;
    }

    /// <summary>Copies a string to native memory that lives until disposal.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The native string.</returns>
    private nint Hold(string text)
    {
        var native = Marshal.StringToHGlobalUni(text);
        _held.Add(native);
        return native;
    }
}
