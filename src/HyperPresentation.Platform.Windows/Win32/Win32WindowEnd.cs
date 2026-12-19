// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace HyperPresentation.Platform.Windows.Win32;

/// <summary>Ends a window so that no message reaches this library again, whichever thread ends it.</summary>
[SupportedOSPlatform("windows")]
internal static class Win32WindowEnd
{
    /// <summary>The slot of the window's procedure, GWLP_WNDPROC.</summary>
    private const int ProcedureSlot = -4;

    /// <summary>The WM_CLOSE message, which the system's own procedure answers by destroying the window.</summary>
    private const uint CloseMessage = 0x0010;

    /// <summary>Gets the address of the system's own window procedure.</summary>
    private static nint SystemProcedure { get; } = NativeLibrary.GetExport(NativeMethods.GetModuleHandle("user32.dll"), "DefWindowProcW");

    /// <summary>Gives a window back to the system's own procedure and destroys it.</summary>
    /// <param name="window">The window.</param>
    /// <remarks>
    /// Only the thread that made a window can destroy it. On any other thread the window lives on until its own thread next reads its
    /// messages, or ends. Windows may send it messages while that thread ends, after the runtime has left the thread, and a managed
    /// procedure would then end the process.
    /// </remarks>
    internal static void End(nint window)
    {
        _ = NativeMethods.SetWindowLongPtr(window, ProcedureSlot, SystemProcedure);
        if (NativeMethods.DestroyWindow(window) == 0)
        {
            _ = NativeMethods.PostMessage(window, CloseMessage, 0, 0);
        }
    }
}
