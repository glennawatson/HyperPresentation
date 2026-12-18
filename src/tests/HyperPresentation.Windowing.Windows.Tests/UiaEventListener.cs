// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32.SafeHandles;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Makes this process a UI Automation client that listens for property changes of a window's elements, the way a screen reader does, so the
/// provider has a listener to raise its events for. Nothing is done with the events that arrive.
/// </summary>
[SupportedOSPlatform("windows")]
internal sealed unsafe class UiaEventListener : IDisposable
{
    /// <summary>The UI Automation event of a changed property.</summary>
    private const int PropertyChangedEvent = 20_004;

    /// <summary>The UI Automation Name property.</summary>
    private const int NameProperty = 30_005;

    /// <summary>The tree scope of an element, its children and all its descendants.</summary>
    private const int WholeSubtree = 7;

    /// <summary>The size of a UiaCacheRequest on 64-bit Windows.</summary>
    private const int RequestSize = 48;

    /// <summary>The offset of the scope in a UiaCacheRequest.</summary>
    private const int ScopeOffset = 8;

    /// <summary>The registration with UI Automation.</summary>
    private readonly RegistrationHandle _registration;

    /// <summary>The node the listener is registered on.</summary>
    private readonly NodeHandle _node;

    /// <summary>Initializes a new instance of the <see cref="UiaEventListener"/> class.</summary>
    /// <param name="node">The node.</param>
    /// <param name="registration">The registration.</param>
    private UiaEventListener(NodeHandle node, RegistrationHandle registration)
    {
        _node = node;
        _registration = registration;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _registration.Dispose();
        _node.Dispose();
    }

    /// <summary>Starts listening for the property changes of a window's elements.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The listener, or <see langword="null"/> when UI Automation would not take it.</returns>
    internal static UiaEventListener? Start(long window)
    {
        var node = new NodeHandle();
        if (NativeMethods.NodeFromHandle((nint)window, out var found) < 0 || found == 0)
        {
            node.Dispose();
            return null;
        }

        node.Set(found);

        // A request that asks for the true condition, which a condition made of zero bytes means, and nothing else.
        byte* request = stackalloc byte[RequestSize];
        int* condition = stackalloc int[1];
        new Span<byte>(request, RequestSize).Clear();
        *condition = 0;
        *(int**)request = condition;
        *(int*)(request + ScopeOffset) = WholeSubtree;
        int* properties = stackalloc int[1];
        *properties = NameProperty;
        var result = NativeMethods.AddEvent(found, PropertyChangedEvent, &OnEvent, WholeSubtree, properties, 1, request, out var registration);
        if (result >= 0)
        {
            return new(node, new(registration));
        }

        node.Dispose();
        return null;
    }

    /// <summary>Receives an event. The listener only needs to exist, so it does nothing with it.</summary>
    /// <param name="arguments">The event's arguments.</param>
    /// <param name="data">The data the request asked for.</param>
    /// <param name="structure">The tree structure the request asked for.</param>
    [UnmanagedCallersOnly]
    private static void OnEvent(nint arguments, nint data, nint structure)
    {
        // Nothing to do: the test only needs the provider to see a listener.
    }

    /// <summary>A UI Automation node that is released with the handle.</summary>
    private sealed class NodeHandle : SafeHandleZeroOrMinusOneIsInvalid
    {
        /// <summary>Initializes a new instance of the <see cref="NodeHandle"/> class.</summary>
        internal NodeHandle()
            : base(true)
        {
        }

        /// <summary>Takes the node the handle holds.</summary>
        /// <param name="node">The node.</param>
        internal void Set(nint node) => SetHandle(node);

        /// <inheritdoc/>
        protected override bool ReleaseHandle() => NativeMethods.NodeRelease(handle) >= 0;
    }

    /// <summary>A UI Automation event registration that is removed with the handle.</summary>
    private sealed class RegistrationHandle : SafeHandleZeroOrMinusOneIsInvalid
    {
        /// <summary>Initializes a new instance of the <see cref="RegistrationHandle"/> class.</summary>
        /// <param name="registration">The registration.</param>
        internal RegistrationHandle(nint registration)
            : base(true) => SetHandle(registration);

        /// <inheritdoc/>
        protected override bool ReleaseHandle() => NativeMethods.RemoveEvent(handle) >= 0;
    }
}
