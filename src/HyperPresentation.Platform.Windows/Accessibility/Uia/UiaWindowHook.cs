// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using HyperPresentation.Rendering.Direct3D;

namespace HyperPresentation.Platform.Windows.Accessibility.Uia;

/// <summary>
/// Answers UI Automation's request for a window's root element with this app's own, by sitting in front of the window's procedure.
/// Any failure passes the request on to the window's own procedure, so a screen reader still gets the UI framework's elements.
/// </summary>
[DebuggerDisplay("UiaWindowHook: {_window}")]
[SupportedOSPlatform("windows")]
public sealed class UiaWindowHook : IDisposable
{
    /// <summary>The number that tells this subclass from any other on the window's procedure.</summary>
    private const nuint SubclassId = 0x48595044;

    /// <summary>The window's number; the hook borrows the window and does not own it.</summary>
    private readonly long _window;

    /// <summary>Called once the window has gone, so the owner can forget the hook.</summary>
    private readonly Action<long> _gone;

    /// <summary>Keeps the hook alive and gives the procedure a way back to it.</summary>
    private GCHandle _self;

    /// <summary>Set to 1 once the handle has been let go of.</summary>
    private int _released;

    /// <summary>Initializes a new instance of the <see cref="UiaWindowHook"/> class.</summary>
    /// <param name="window">The window's number.</param>
    /// <param name="elements">The elements to answer with.</param>
    /// <param name="gone">Called once the window has gone.</param>
    private UiaWindowHook(long window, UiaElements elements, Action<long> gone)
    {
        _window = window;
        Elements = elements;
        _gone = gone;
    }

    /// <summary>Gets the elements to answer with.</summary>
    internal UiaElements Elements { get; }

    /// <summary>Puts the hook in front of a window's procedure. Call it on the window's own thread.</summary>
    /// <param name="window">The window's number.</param>
    /// <param name="elements">The elements to answer with.</param>
    /// <param name="gone">Called once the window has gone.</param>
    /// <returns>The hook, or <see langword="null"/> when Windows refused it.</returns>
    public static UiaWindowHook? Install(long window, UiaElements elements, Action<long> gone)
    {
        // Some SetWindowSubclass implementations report success for a handle that names no window, which would leave a hook that never lets go.
        if (!Win32WindowHandle.Exists((nint)window))
        {
            return null;
        }

        var hook = new UiaWindowHook(window, elements, gone);
        hook._self = GCHandle.Alloc(hook);
        if (NativeMethods.SetWindowSubclass((nint)window, UiaSubclassCallbacks.ProcedureAddress(), SubclassId, (nuint)GCHandle.ToIntPtr(hook._self)) == 0)
        {
            hook._self.Free();
            return null;
        }

        // A screen reader that already asked the window for its elements holds the UI framework's; make it ask again.
        _ = NativeMethods.UiaReturnRawElementProvider((nint)window, 0, 0, 0);
        return hook;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (Volatile.Read(ref _released) != 0)
        {
            return;
        }

        _ = NativeMethods.UiaReturnRawElementProvider((nint)_window, 0, 0, 0);

        // Removing the subclass only works from the window's own thread. On any other it stays, with its handle, until the window is
        // destroyed and the hook lets go of itself.
        if (NativeMethods.RemoveWindowSubclass((nint)_window, UiaSubclassCallbacks.ProcedureAddress(), SubclassId) != 0)
        {
            Release();
        }
    }

    /// <summary>Answers a request for the window's root element.</summary>
    /// <param name="wordParameter">The message's first parameter.</param>
    /// <param name="longParameter">The message's second parameter.</param>
    /// <returns>The result to return from the message, or 0 when the tree has no element for the window.</returns>
    internal nint Answer(nuint wordParameter, nint longParameter)
    {
        if (Elements.RootOfWindow(_window) is not { } root)
        {
            return 0;
        }

        var pointer = NativeMethods.ComPointerOf<IRawElementProviderSimple>(root);
        try
        {
            return NativeMethods.UiaReturnRawElementProvider((nint)_window, wordParameter, longParameter, pointer);
        }
        finally
        {
            _ = Marshal.Release(pointer);
        }
    }

    /// <summary>Takes the hook off a window that is being destroyed.</summary>
    internal void Forget()
    {
        _ = NativeMethods.RemoveWindowSubclass((nint)_window, UiaSubclassCallbacks.ProcedureAddress(), SubclassId);
        _gone(_window);
        Release();
    }

    /// <summary>Lets go of the handle that keeps the hook alive, once, however many threads end the hook.</summary>
    private void Release()
    {
        if (Interlocked.Exchange(ref _released, 1) == 0)
        {
            _self.Free();
        }
    }
}
