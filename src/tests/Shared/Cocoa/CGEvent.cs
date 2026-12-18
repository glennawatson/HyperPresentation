// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Testing.Cocoa;

/// <summary>A Core Graphics event, as the window server makes.</summary>
internal sealed class CGEvent : IDisposable
{
    /// <summary>The wheels a scroll gives amounts for: vertical and sideways.</summary>
    private const uint Wheels = 2;

    /// <summary>Initializes a new instance of the <see cref="CGEvent"/> class over an event the caller owns.</summary>
    /// <param name="handle">The event.</param>
    private CGEvent(nint handle) => Object = new(handle);

    /// <summary>Gets the event.</summary>
    public ObjectiveCObject Object { get; }

    /// <inheritdoc/>
    public void Dispose() => NativeObjects.Holds.Release(Object.ToPointer());

    /// <summary>Makes a scroll.</summary>
    /// <param name="units">Pixels or lines.</param>
    /// <param name="vertical">The vertical amount.</param>
    /// <param name="horizontal">The sideways amount.</param>
    /// <returns>The event.</returns>
    internal static CGEvent Scroll(CGScrollEventUnit units, int vertical, int horizontal) =>
        new(NativeMethods.CreateScrollEvent(0, (uint)units, Wheels, vertical, horizontal, 0));

    /// <summary>Makes a mouse button event.</summary>
    /// <param name="type">Down or up.</param>
    /// <param name="position">Where the pointer is.</param>
    /// <param name="button">The button.</param>
    /// <returns>The event.</returns>
    internal static CGEvent Mouse(CGEventType type, CGPoint position, CGMouseButton button) =>
        new(NativeMethods.CreateMouseEvent(0, (uint)type, position, (uint)button));
}
