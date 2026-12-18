// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using Microsoft.Win32.SafeHandles;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>
/// Owns a connection to an X server and closes it. The handle holds one reference of its own from the moment it is made until <see cref="LetGo"/> is called, so a window that is
/// never closed keeps its connection open, instead of the garbage collector closing it from a finalizer while a Vulkan surface made on that connection still exists.
/// </summary>
/// <remarks>Internal: it closes the display pointer it is given when it is released, so a caller with a made-up pointer would crash the process.</remarks>
[DebuggerDisplay("X11DisplayHandle: {Value}")]
internal sealed class X11DisplayHandle : SafeHandleZeroOrMinusOneIsInvalid
{
    /// <summary>Initializes a new instance of the <see cref="X11DisplayHandle"/> class.</summary>
    /// <param name="display">The connection, which the handle owns.</param>
    internal X11DisplayHandle(nint display)
        : base(true)
    {
        SetHandle(display);
        var held = false;
        DangerousAddRef(ref held);
    }

    /// <summary>Gets the connection.</summary>
    internal nint Value
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => handle;
    }

    /// <summary>Lets go of the handle's own reference and closes the connection.</summary>
    internal void LetGo()
    {
        DangerousRelease();
        Dispose();
    }

    /// <summary>Gives up a lost connection without closing it, as closing waits on the input method for good.</summary>
    internal void Abandon()
    {
        SetHandleAsInvalid();
        Dispose();
    }

    /// <inheritdoc/>
    protected override bool ReleaseHandle()
    {
        X11Display.Close(handle);
        return true;
    }
}
