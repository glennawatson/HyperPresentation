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

    /// <summary>Gets the name of the last input offered.</summary>
    internal string LastInput { get; private set; } = string.Empty;

    /// <summary>Gets a value indicating whether a press on the content was cancelled.</summary>
    internal bool IsCancelled { get; private set; }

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
    public bool PointerDown(in PointerInput pointer, in LayoutRect bounds) => Record(nameof(PointerDown), bounds);

    /// <inheritdoc/>
    public bool PointerUp(in PointerInput pointer, in LayoutRect bounds) => Record(nameof(PointerUp), bounds);

    /// <inheritdoc/>
    public bool PointerMoved(in PointerInput pointer, in LayoutRect bounds) => Record(nameof(PointerMoved), bounds);

    /// <inheritdoc/>
    public bool Scrolled(in ScrollInput scroll, in LayoutRect bounds) => Record(nameof(Scrolled), bounds);

    /// <inheritdoc/>
    public bool KeyDown(in KeyInput key, in LayoutRect bounds) => Record(nameof(KeyDown), bounds);

    /// <inheritdoc/>
    public bool KeyUp(in KeyInput key, in LayoutRect bounds) => Record(nameof(KeyUp), bounds);

    /// <inheritdoc/>
    public bool TextInput(in TypedCharacter typed, in LayoutRect bounds) => Record(nameof(TextInput), bounds);

    /// <inheritdoc/>
    public void PointerCancelled(in PointerInput pointer, in LayoutRect bounds) => IsCancelled = true;

    /// <summary>Notes an input.</summary>
    /// <param name="input">Its name.</param>
    /// <param name="bounds">The viewport it came with.</param>
    /// <returns>What the test asked for.</returns>
    private bool Record(string input, in LayoutRect bounds)
    {
        Handled++;
        LastInput = input;
        InputBounds = bounds;
        return Takes;
    }
}
