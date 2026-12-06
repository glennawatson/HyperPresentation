// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Tests;

/// <summary>Canvas content that counts what it is asked, takes the events it is told to, and rests or animates as told.</summary>
[DebuggerDisplay("RecordingCanvasContent: {Painted} painted, {Handled} events")]
internal sealed class RecordingCanvasContent : ICanvasContent
{
    /// <summary>Gets or sets a value indicating whether the content takes the events offered.</summary>
    internal bool Takes { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether the content asks to be drawn again.</summary>
    internal bool Animates { get; set; }

    /// <summary>Gets the number of frames drawn.</summary>
    internal int Painted { get; private set; }

    /// <summary>Gets the number of events offered.</summary>
    internal int Handled { get; private set; }

    /// <summary>Gets the kind of the last event offered.</summary>
    internal WindowEventKind LastKind { get; private set; }

    /// <summary>Gets a value indicating whether the last frame said the canvas had the keyboard.</summary>
    internal bool HadKeyboard { get; private set; }

    /// <summary>Gets the viewport given to the last frame.</summary>
    internal LayoutRect PaintedBounds { get; private set; }

    /// <summary>Gets the clip given to the last frame.</summary>
    internal LayoutRect PaintedClip { get; private set; }

    /// <summary>Gets the viewport given to the last input event.</summary>
    internal LayoutRect InputBounds { get; private set; }

    /// <inheritdoc/>
    public bool Paint(IFramePass pass, in CanvasFrame frame)
    {
        Painted++;
        HadKeyboard = frame.HasKeyboard;
        PaintedBounds = frame.Bounds;
        PaintedClip = frame.Clip;
        return Animates;
    }

    /// <inheritdoc/>
    public bool Handle(in WindowEvent windowEvent, in LayoutRect bounds)
    {
        Handled++;
        LastKind = windowEvent.Kind;
        InputBounds = bounds;
        return Takes;
    }
}
