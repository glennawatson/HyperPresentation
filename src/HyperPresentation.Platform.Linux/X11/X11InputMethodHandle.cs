// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.InteropServices;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>Owns an X input method, closing it with its input context.</summary>
/// <remarks>
/// Internal: it is only the owner behind <see cref="X11InputMethod"/>. The window disposes it before it closes the display, which the input
/// method needs.
/// </remarks>
[DebuggerDisplay("X11InputMethodHandle: {handle}")]
internal sealed class X11InputMethodHandle : SafeHandle
{
    /// <summary>What the context's callbacks are given, which lives as long as the context.</summary>
    private GCHandle<X11Preedit> _client;

    /// <summary>Initializes a new instance of the <see cref="X11InputMethodHandle"/> class.</summary>
    /// <param name="method">The input method, or 0 for none.</param>
    internal X11InputMethodHandle(nint method)
        : base(0, true) => SetHandle(method);

    /// <inheritdoc/>
    public override bool IsInvalid => handle == 0;

    /// <summary>Gets or sets the input context, destroyed before the method is closed.</summary>
    internal nint Context { get; set; }

    /// <summary>Gets the input method.</summary>
    internal nint Method => handle;

    /// <summary>Makes the client data the callbacks of a context are given.</summary>
    /// <param name="preedit">The preedit the callbacks change.</param>
    /// <returns>The client data.</returns>
    internal nint ClientData(X11Preedit preedit)
    {
        if (!_client.IsAllocated)
        {
            _client = new(preedit);
        }

        return GCHandle<X11Preedit>.ToIntPtr(_client);
    }

    /// <inheritdoc/>
    protected override bool ReleaseHandle()
    {
        if (Context != 0)
        {
            NativeMethods.XDestroyIC(Context);
            Context = 0;
        }

        _ = NativeMethods.XCloseIM(handle);
        _client.Dispose();
        return true;
    }
}
