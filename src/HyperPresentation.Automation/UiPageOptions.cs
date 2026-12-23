// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Automation;

/// <summary>How a <see cref="UiPage"/> opens its window and how long its steps wait.</summary>
[DebuggerDisplay("UiPageOptions: {Width} x {Height}, timeout {Timeout}")]
public sealed record UiPageOptions
{
    /// <summary>The seconds a step waits unless told otherwise.</summary>
    private const int DefaultTimeoutSeconds = 5;

    /// <summary>The milliseconds between moving frames unless told otherwise, as on a display that refreshes 60 times a second.</summary>
    private const int DefaultFrameMilliseconds = 16;

    /// <summary>Gets the width of the window's drawing area in device pixels.</summary>
    public int Width { get; init; } = 800;

    /// <summary>Gets the height of the window's drawing area in device pixels.</summary>
    public int Height { get; init; } = 600;

    /// <summary>Gets the device pixels per logical pixel.</summary>
    public double Scale { get; init; } = 1;

    /// <summary>Gets the longest a step waits for the window to be ready for it before it fails with a <see cref="TimeoutException"/>.</summary>
    public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(DefaultTimeoutSeconds);

    /// <summary>Gets the time between frames while something in the window is moving, as a display's refresh gives a real window.</summary>
    public TimeSpan FrameDelay { get; init; } = TimeSpan.FromMilliseconds(DefaultFrameMilliseconds);

    /// <summary>Gets how the window looks, for a page opened from a tree of elements.</summary>
    public UiWindowOptions Window { get; init; } = new("Automation", 0, 0);

    /// <summary>Gets what the window tells the controls about its platform, or <see langword="null"/> for the headless window's own.</summary>
    public PlatformTraits? Traits { get; init; }
}
