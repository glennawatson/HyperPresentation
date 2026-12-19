// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;

namespace HyperPresentation.Platform.Windows.Win32;

/// <summary>Registers the window class and takes its messages.</summary>
internal static class Win32WindowClass
{
    /// <summary>The WM_NCCREATE message, which carries the creation parameter.</summary>
    private const uint NonClientCreate = 0x0081;

    /// <summary>The size of a WNDCLASSEXW in bytes on 64-bit Windows.</summary>
    private const int WindowClassSize = 80;

    /// <summary>The offset of the large icon in a WNDCLASSEXW.</summary>
    private const int IconOffset = 32;

    /// <summary>The offset of the small icon in a WNDCLASSEXW.</summary>
    private const int SmallIconOffset = 72;

    /// <summary>The window procedure shared by every window of the class.</summary>
    /// <param name="window">The window.</param>
    /// <param name="message">The message.</param>
    /// <param name="primary">The first parameter.</param>
    /// <param name="secondary">The second parameter.</param>
    /// <returns>The result for the message.</returns>
    /// <remarks>Internal so the native layer in <see cref="Win32WindowCallbacks"/>, which Windows calls with the raw message, can reach it.</remarks>
    internal static nint WindowProcedure(nint window, uint message, nuint primary, nint secondary)
    {
        // Only the creation of the window carries its owner. Any program may send this message again with an address of its own.
        if (message == NonClientCreate && NativeMethods.GetWindowLongPtr(window, Win32Window.UserDataSlot) == 0)
        {
            _ = NativeMethods.SetWindowLongPtr(window, Win32Window.UserDataSlot, Marshal.ReadIntPtr(secondary));
        }

        var target = NativeMethods.GetWindowLongPtr(window, Win32Window.UserDataSlot);
        return target == 0
            ? NativeMethods.DefWindowProc(window, message, primary, secondary)
            : GCHandle<Win32Window>.FromIntPtr(target).Target.Dispatch(window, message, primary, secondary);
    }

    /// <summary>Registers the window class. A class that already exists from an earlier window is reused.</summary>
    /// <param name="instance">The module handle.</param>
    internal static void RegisterClass(nint instance)
    {
        Span<byte> windowClass = stackalloc byte[WindowClassSize];
        windowClass.Clear();

        // Windows copies the class name when it registers the class, so the native copy of it lives only for the call.
        var name = Marshal.StringToCoTaskMemUni(Win32Window.ClassName);
        try
        {
            MemoryMarshal.Write(windowClass, (uint)WindowClassSize);
            MemoryMarshal.Write(windowClass[Win32Cursors.ProcedureOffset..], Win32WindowCallbacks.ProcedureAddress());
            MemoryMarshal.Write(windowClass[Win32Cursors.InstanceOffset..], instance);
            MemoryMarshal.Write(windowClass[Win32Cursors.ClassNameOffset..], name);
            MemoryMarshal.Write(windowClass[IconOffset..], Win32AppIcon.Load(instance, Win32AppIcon.Large));
            MemoryMarshal.Write(windowClass[SmallIconOffset..], Win32AppIcon.Load(instance, Win32AppIcon.Small));
            _ = NativeMethods.RegisterClass(windowClass);
        }
        finally
        {
            Marshal.FreeCoTaskMem(name);
        }
    }
}
