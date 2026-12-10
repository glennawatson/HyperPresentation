// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Platform.Windows.Accessibility.Uia;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace HyperPresentation.Platform.Windows.Accessibility;

/// <summary>
/// Serves the app's elements to screen readers on Windows through UI Automation, so a screen reader gets heading levels, places in
/// a list and the page text that the UI framework's own elements lack. Each window the server is given answers UI Automation
/// with the elements of the tree; a window it was not given keeps the UI framework's.
/// </summary>
[DebuggerDisplay("WindowsAccessibilityServer: {_hooks.Count} windows")]
public sealed class WindowsAccessibilityServer : IDisposable
{
    /// <summary>The Windows setting that says a screen reader is running (<c>SPI_GETSCREENREADER</c>).</summary>
    private const uint GetScreenReader = 0x0046;

    /// <summary>The elements served.</summary>
    private readonly UiaElements _elements;

    /// <summary>Raises events as the tree changes.</summary>
    private readonly UiaEvents _events;

    /// <summary>The hook on each window, by the window's number.</summary>
    private readonly Dictionary<long, UiaWindowHook> _hooks = [];

    /// <summary>Guards <see cref="_hooks"/>.</summary>
    private readonly Lock _gate = new();

    /// <summary>Initializes a new instance of the <see cref="WindowsAccessibilityServer"/> class.</summary>
    /// <param name="tree">The elements to serve.</param>
    /// <param name="logger">The logger problems are reported to.</param>
    private WindowsAccessibilityServer(IAccessibleTree tree, ILogger logger)
    {
        _elements = new(tree, logger);
        _events = UiaEvents.Start(_elements);
    }

    /// <summary>Checks whether a screen reader or another UI Automation client has asked for events, or Windows says a screen reader is running.</summary>
    /// <returns>Whether one is; <see langword="false"/> on a system that is not Windows.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsAssistiveTechnologyListening() => IsListening(OperatingSystem.IsWindows(), NativeMethods.UiaClientsAreListening, IsScreenReaderFlagSet);

    /// <summary>Starts serving the app's elements. Windows are given to it with <see cref="AttachWindow"/>.</summary>
    /// <param name="tree">The elements to serve.</param>
    /// <returns>The server, to dispose when the app no longer serves elements.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static WindowsAccessibilityServer Start(IAccessibleTree tree) => Start(tree, NullLogger.Instance);

    /// <summary>Starts serving the elements to UI Automation, reporting problems to a logger.</summary>
    /// <param name="tree">The elements to serve.</param>
    /// <param name="logger">The logger problems are reported to.</param>
    /// <returns>The server, to dispose when the elements are no longer served.</returns>
    public static WindowsAccessibilityServer Start(IAccessibleTree tree, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(tree);
        ArgumentNullException.ThrowIfNull(logger);
        return new(tree, logger);
    }

    /// <summary>Makes a window answer UI Automation with the app's elements. Call it on the window's own thread; giving the same window again does nothing.</summary>
    /// <param name="window">The window's handle, as a number.</param>
    public void AttachWindow(long window)
    {
        lock (_gate)
        {
            if (_hooks.ContainsKey(window))
            {
                return;
            }

            if (UiaWindowHook.Install(window, _elements, Forget) is { } hook)
            {
                _hooks[window] = hook;
            }
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _events.Dispose();
        UiaWindowHook[] hooks;
        lock (_gate)
        {
            hooks = [.. _hooks.Values];
            _hooks.Clear();
        }

        foreach (var hook in hooks)
        {
            hook.Dispose();
        }
    }

    /// <summary>Reads Windows's setting that says a screen reader is running, which screen readers switch on as they start.</summary>
    /// <returns>Whether the setting is on.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool IsScreenReaderFlagSet() => FlagSet(NativeMethods.SystemParametersInfo(GetScreenReader, 0, out var running, 0), running);

    /// <summary>Tells whether Windows read a setting and found it on.</summary>
    /// <param name="read">What SystemParametersInfo returned: 0 when it could not read the setting.</param>
    /// <param name="value">The setting, which counts only when it was read.</param>
    /// <returns>Whether the setting was read and is on.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool FlagSet(int read, int value) => read != 0 && value != 0;

    /// <summary>Tells whether assistive technology is listening on Windows.</summary>
    /// <param name="clients">What UiaClientsAreListening returned: not 0 when a UI Automation client asked for events.</param>
    /// <param name="screenReaderFlag">Reads the setting screen readers switch on, asked only when no client listens.</param>
    /// <returns>Whether one is listening.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool IsListening(int clients, Func<bool> screenReaderFlag) => clients != 0 || screenReaderFlag();

    /// <summary>Tells whether assistive technology is listening, asking Windows only on Windows.</summary>
    /// <param name="onWindows">Whether the app runs on Windows.</param>
    /// <param name="clients">Asks UI Automation whether a client asked for events.</param>
    /// <param name="screenReaderFlag">Reads the setting screen readers switch on, asked only when no client listens.</param>
    /// <returns><see langword="true"/> on Windows when a client listens or the setting is on.</returns>
    internal static bool IsListening(bool onWindows, Func<int> clients, Func<bool> screenReaderFlag) => onWindows && IsListening(clients(), screenReaderFlag);

    /// <summary>Forgets the hook of a window that has been destroyed.</summary>
    /// <param name="window">The window's number.</param>
    private void Forget(long window)
    {
        lock (_gate)
        {
            _ = _hooks.Remove(window);
        }
    }
}
