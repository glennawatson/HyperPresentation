// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace HyperPresentation.Platform.Windows.Win32;

/// <summary>Drags files out of a window with OLE drag and drop.</summary>
/// <remarks>
/// Source: <c>OleInitialize</c> and <c>DoDragDrop</c> of ole32. The calling thread must be a single threaded apartment. <c>DoDragDrop</c> runs
/// its own message loop until the drag ends.
/// </remarks>
[SupportedOSPlatform("windows")]
public static class Win32FileDrag
{
    /// <summary>The copy effect.</summary>
    private const uint CopyEffect = 1;

    /// <summary>The virtual key of the left mouse button.</summary>
    private const int LeftButtonKey = 0x01;

    /// <summary>The bit <c>GetKeyState</c> sets while a key is down.</summary>
    private const int DownBit = 0x8000;

    /// <summary>Drags files while the left mouse button is held, and returns when the drag ends.</summary>
    /// <param name="paths">The paths of the files.</param>
    /// <returns><see langword="true"/> when the files were dropped, or the drag was cancelled after it started.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool Start(string[] paths) =>
        Start(paths, (NativeMethods.GetKeyState(LeftButtonKey) & DownBit) != 0, Drag);

    /// <summary>Tells whether the system's answer to a drag says the drag ran.</summary>
    /// <param name="result">The answer.</param>
    /// <returns><see langword="true"/> when the files were dropped or the drag was given up.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool Ran(int result) => result is Win32DropSource.Drop or Win32DropSource.Cancel;

    /// <summary>Makes the drag's objects and runs a drag of them, when there is something to drag and a button to drag it with.</summary>
    /// <param name="paths">The paths of the files.</param>
    /// <param name="buttonHeld">Whether the left mouse button is down.</param>
    /// <param name="drag">Runs the drag of a data object by a drop source, and gives the system's answer.</param>
    /// <returns><see langword="true"/> when the drag ran.</returns>
    internal static bool Start(string[] paths, bool buttonHeld, Func<nint, nint, int> drag)
    {
        ArgumentNullException.ThrowIfNull(paths);

        // With no button down there is no drag to give: DoDragDrop would wait for mouse input that may never come.
        if (paths.Length == 0 || !buttonHeld || NativeMethods.OleInitialize(0) < 0)
        {
            return false;
        }

        try
        {
            var data = NativeMethods.ComPointerOf<IWin32DataObject>(new Win32DragDataObject(Win32DropFiles.Build(paths)));
            var source = NativeMethods.ComPointerOf<IWin32DropSource>(new Win32DropSource());
            var result = drag(data, source);
            _ = Marshal.Release(data);
            _ = Marshal.Release(source);
            return Ran(result);
        }
        finally
        {
            NativeMethods.OleUninitialize();
        }
    }

    /// <summary>Runs the system's drag, which returns once mouse input ends it.</summary>
    /// <param name="data">The data object.</param>
    /// <param name="source">The drop source.</param>
    /// <returns>The system's answer.</returns>
    [ExcludeFromCodeCoverage(Justification = "Only mouse input ends a system drag, and no test machine can hold a button without risking a hang.")]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int Drag(nint data, nint source) => NativeMethods.DoDragDrop(data, source, CopyEffect, out _);
}
