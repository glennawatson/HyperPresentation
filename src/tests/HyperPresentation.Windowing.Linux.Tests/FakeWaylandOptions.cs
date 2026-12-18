// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Tests;

/// <summary>What the fake Wayland compositor offers.</summary>
internal sealed record FakeWaylandOptions
{
    /// <summary>Gets the width the compositor gives the window first.</summary>
    internal int Width { get; init; } = 640;

    /// <summary>Gets the height the compositor gives the window first.</summary>
    internal int Height { get; init; } = 480;

    /// <summary>Gets a value indicating whether the compositor offers xdg shell, without which a window cannot open.</summary>
    internal bool HasShell { get; init; } = true;

    /// <summary>Gets a value indicating whether the compositor offers a seat with a pointer and a keyboard.</summary>
    internal bool HasSeat { get; init; } = true;

    /// <summary>Gets a value indicating whether the compositor offers the clipboard and drag and drop.</summary>
    internal bool HasDataDevice { get; init; } = true;

    /// <summary>Gets a value indicating whether the compositor offers a display that reports a scale.</summary>
    internal bool HasOutput { get; init; } = true;

    /// <summary>Gets a value indicating whether the compositor reports scales that are not whole numbers.</summary>
    internal bool HasFractionalScale { get; init; }

    /// <summary>Gets a value indicating whether the compositor can draw the title bar and frame.</summary>
    internal bool HasDecoration { get; init; } = true;

    /// <summary>Gets a value indicating whether the compositor offers the export of a window for dialogs.</summary>
    internal bool HasExporter { get; init; } = true;

    /// <summary>Gets a value indicating whether the compositor takes window icons.</summary>
    internal bool HasToplevelIcon { get; init; }

    /// <summary>Gets a value indicating whether the compositor sets pointer shapes by name.</summary>
    internal bool HasCursorShapes { get; init; } = true;

    /// <summary>Gets a value indicating whether the compositor offers the text input manager that connects to the input method.</summary>
    internal bool HasTextInput { get; init; } = true;

    /// <summary>Gets the version of the text input manager offered.</summary>
    internal uint TextInputVersion { get; init; } = 1;

    /// <summary>Gets a value indicating whether the compositor lets a window ask to come to the front.</summary>
    internal bool HasActivation { get; init; }

    /// <summary>Gets a value indicating whether the activation token granted is empty.</summary>
    internal bool EmptyActivationToken { get; init; }

    /// <summary>Gets a value indicating whether the compositor takes GPU images as buffers.</summary>
    internal bool HasDmabuf { get; init; }

    /// <summary>Gets a value indicating whether the compositor lists the linear layout for the pixel format of GPU images.</summary>
    internal bool DmabufLinear { get; init; } = true;

    /// <summary>Gets a value indicating whether the compositor keeps every frame buffer it is given and never says it is done with one.</summary>
    internal bool KeepBuffers { get; init; }

    /// <summary>
    /// Gets a value indicating whether the compositor asks the window to close just before it first configures it, as when the user
    /// closes a window that is still opening.
    /// </summary>
    internal bool ClosesWhileOpening { get; init; }

    /// <summary>Gets a value indicating whether the compositor reads requests and never answers them.</summary>
    internal bool Mute { get; init; }

    /// <summary>Gets a value indicating whether the compositor hangs up when it is first asked for something.</summary>
    internal bool HangsUp { get; init; }

    /// <summary>Gets what the compositor does when it is asked to make a buffer of a GPU image.</summary>
    internal FakeDmabufAnswer DmabufAnswer { get; init; } = FakeDmabufAnswer.Created;
}
