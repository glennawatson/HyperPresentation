// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.JavaScript;

namespace HyperPresentation.Platform.Browser;

/// <summary>
/// The ARIA mirror of a canvas of the page. It only passes each call to the page, so it has nothing a test outside a browser can
/// run: the tests that run in a browser cover it, and the bridge's logic is tested with a mirror of their own.
/// </summary>
[ExcludeFromCodeCoverage]
[DebuggerDisplay("PageAria")]
public sealed class PageAria : IAriaPage
{
    /// <summary>The mirror's state in the page.</summary>
    private readonly JSObject _aria;

    /// <summary>One once the mirror is disposed.</summary>
    private int _disposed;

    /// <summary>Initializes a new instance of the <see cref="PageAria"/> class.</summary>
    /// <param name="aria">The mirror's state in the page.</param>
    internal PageAria(JSObject aria) => _aria = aria;

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Listen(Action<int> activated) => NativeMethods.AriaListen(_aria, activated);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SetElement(int id, in AriaElement element) =>
        NativeMethods.AriaSet(_aria, id, element.Role, element.Label, element.Text, element.Description, element.Attributes);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SetChildren(int id, ReadOnlySpan<int> children) =>
        NativeMethods.AriaChildren(_aria, id, MemoryMarshal.CreateSpan(ref MemoryMarshal.GetReference(children), children.Length));

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SetRoot(int id) => NativeMethods.AriaRoot(_aria, id);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Remove(int id) => NativeMethods.AriaRemove(_aria, id);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SetFocus(int id) => NativeMethods.AriaFocus(_aria, id);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Announce(string message) => NativeMethods.AriaAnnounce(_aria, message);

    /// <inheritdoc/>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        NativeMethods.AriaDetach(_aria);
        _aria.Dispose();
    }
}
