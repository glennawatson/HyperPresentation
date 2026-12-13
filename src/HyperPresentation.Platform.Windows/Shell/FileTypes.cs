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
[DebuggerDisplay("FileTypes: {_held.Count} native blocks held")]
public sealed unsafe class FileTypes : IDisposable
{
    /// <summary>The IFileDialog.SetFileTypes slot.</summary>
    private const int SetFileTypes = 4;

    /// <summary>The pointers in each COMDLG_FILTERSPEC: the name and the patterns.</summary>
    private const int SpecSize = 2;

    /// <summary>The native strings and the array, freed on disposal.</summary>
    private readonly List<nint> _held = [];

    /// <summary>Gives a dialog the kinds of file it offers.</summary>
    /// <param name="dialog">The IFileDialog.</param>
    /// <param name="filters">The kinds of file; empty offers every file.</param>
    /// <returns>What holds the strings until the dialog closes.</returns>
    public static FileTypes Set(nint dialog, IReadOnlyList<FileFilter> filters)
    {
        var types = new FileTypes();
        if (filters.Count == 0)
        {
            return types;
        }

        // Each COMDLG_FILTERSPEC is a name and a pattern list such as "*.pdf;*.xps".
        var specs = (nint*)Marshal.AllocHGlobal(filters.Count * SpecSize * sizeof(nint));
        types._held.Add((nint)specs);
        for (var i = 0; i < filters.Count; i++)
        {
            specs[i * SpecSize] = types.Hold(filters[i].Name);
            specs[(i * SpecSize) + 1] = types.Hold(string.Join(';', filters[i].Patterns));
        }

        var call = (delegate* unmanaged[Stdcall]<nint, uint, nint*, int>)(*(nint**)dialog)[SetFileTypes];
        Marshal.ThrowExceptionForHR(call(dialog, (uint)filters.Count, specs));
        return types;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        foreach (var held in _held)
        {
            Marshal.FreeHGlobal(held);
        }

        _held.Clear();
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
