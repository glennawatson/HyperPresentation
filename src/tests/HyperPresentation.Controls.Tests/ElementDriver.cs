// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using HyperPresentation.Text;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Tests;

/// <summary>Puts an element tree in a host over a CPU frame and drives it with pointer and key events the way a window would.</summary>
internal sealed class ElementDriver : IDisposable
{
    /// <summary>The default side of the viewport.</summary>
    private const int DefaultSide = 600;

    /// <summary>One half.</summary>
    private const double Half = 0.5;

    /// <summary>Initializes a new instance of the <see cref="ElementDriver"/> class with a square viewport.</summary>
    /// <param name="content">The tree.</param>
    internal ElementDriver(IElement content)
        : this(content, DefaultSide, DefaultSide)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ElementDriver"/> class.</summary>
    /// <param name="content">The tree.</param>
    /// <param name="width">The viewport's width.</param>
    /// <param name="height">The viewport's height.</param>
    internal ElementDriver(IElement content, int width, int height)
        : this(content, width, height, new BlockTextPainter())
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ElementDriver"/> class with a given text painter.</summary>
    /// <param name="content">The tree.</param>
    /// <param name="width">The viewport's width.</param>
    /// <param name="height">The viewport's height.</param>
    /// <param name="text">The text painter.</param>
    internal ElementDriver(IElement content, int width, int height, ITextPainter text)
    {
        Frame = new(width, height);
        Host = ElementHost.Attach(content, TestLook.For(Frame.Shapes, text));
        Host.Resize(new(0, 0, width, height));
        Layout();
    }

    /// <summary>Gets the frame.</summary>
    internal CpuFrame Frame { get; }

    /// <summary>Gets the host.</summary>
    internal ElementHost Host { get; }

    /// <inheritdoc/>
    public void Dispose()
    {
        Host.Dispose();
        Frame.Dispose();
    }

    /// <summary>Gets the middle column of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The column.</returns>
    internal static double MiddleX(IElement element) => element.Bounds.X + (element.Bounds.Width * Half);

    /// <summary>Gets the middle row of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The row.</returns>
    internal static double MiddleY(IElement element) => element.Bounds.Y + (element.Bounds.Height * Half);

    /// <summary>Resizes the viewport and lays the tree out again.</summary>
    /// <param name="width">The new width.</param>
    /// <param name="height">The new height.</param>
    internal void Resize(int width, int height)
    {
        Host.Resize(new(0, 0, width, height));
        Layout();
    }

    /// <summary>Lays the tree out again.</summary>
    internal void Layout() => _ = ElementLayout.Update(Host);

    /// <summary>Draws a frame and lays out first when needed.</summary>
    internal void Paint()
    {
        Layout();
        using var pass = Frame.Backend.BeginFrame();
        ElementPainter.Paint(pass, Host);
    }

    /// <summary>Clears the frame to a colour, as a window does with its background, then draws a frame.</summary>
    /// <param name="background">The colour as 0xAARRGGBB.</param>
    internal void Paint(uint background)
    {
        Layout();
        using var pass = Frame.Backend.BeginFrame();
        pass.Clear(background);
        ElementPainter.Paint(pass, Host);
    }

    /// <summary>Sends an event to the host.</summary>
    /// <param name="kind">The kind.</param>
    /// <param name="x">The x.</param>
    /// <param name="y">The y.</param>
    /// <param name="code">The code.</param>
    /// <param name="held">The modifiers.</param>
    /// <returns>Whether the tree used it.</returns>
    internal bool Send(WindowEventKind kind, int x, int y, uint code, KeyModifiers held) =>
        ElementInput.Handle(Host, new(kind, x, y, code, (uint)held));

    /// <summary>Presses the left button at a point.</summary>
    /// <param name="x">The x.</param>
    /// <param name="y">The y.</param>
    /// <returns>Whether the tree used it.</returns>
    internal bool Down(double x, double y) => Send(WindowEventKind.PointerDown, (int)x, (int)y, (uint)PointerButtons.Left, KeyModifiers.None);

    /// <summary>Presses the left button at a point with modifiers held.</summary>
    /// <param name="x">The x.</param>
    /// <param name="y">The y.</param>
    /// <param name="held">The modifiers.</param>
    /// <returns>Whether the tree used it.</returns>
    internal bool Down(double x, double y, KeyModifiers held) => Send(WindowEventKind.PointerDown, (int)x, (int)y, (uint)PointerButtons.Left, held);

    /// <summary>Releases the left button at a point.</summary>
    /// <param name="x">The x.</param>
    /// <param name="y">The y.</param>
    /// <returns>Whether the tree used it.</returns>
    internal bool Up(double x, double y) => Send(WindowEventKind.PointerUp, (int)x, (int)y, (uint)PointerButtons.Left, KeyModifiers.None);

    /// <summary>Moves the pointer to a point.</summary>
    /// <param name="x">The x.</param>
    /// <param name="y">The y.</param>
    /// <returns>Whether anything changed.</returns>
    internal bool Move(double x, double y) => Send(WindowEventKind.PointerMoved, (int)x, (int)y, 0, KeyModifiers.None);

    /// <summary>Clicks at a point.</summary>
    /// <param name="x">The x.</param>
    /// <param name="y">The y.</param>
    internal void ClickAt(double x, double y)
    {
        _ = Down(x, y);
        _ = Up(x, y);
    }

    /// <summary>Clicks the middle of an element.</summary>
    /// <param name="element">The element.</param>
    internal void Click(IElement element) => ClickAt(MiddleX(element), MiddleY(element));

    /// <summary>Clicks a point a fraction across an element and the middle down it.</summary>
    /// <param name="element">The element.</param>
    /// <param name="fraction">The fraction across.</param>
    internal void ClickAcross(IElement element, double fraction) => ClickAt(element.Bounds.X + (element.Bounds.Width * fraction), MiddleY(element));

    /// <summary>Moves the pointer to the middle of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>Whether anything changed.</returns>
    internal bool MoveTo(IElement element) => Move(MiddleX(element), MiddleY(element));

    /// <summary>Takes the pointer out of the window.</summary>
    /// <returns>Whether a control was under it.</returns>
    internal bool Leave() => Send(WindowEventKind.PointerLeft, 0, 0, 0, KeyModifiers.None);

    /// <summary>Presses a key.</summary>
    /// <param name="key">The key.</param>
    /// <returns>Whether the tree used it.</returns>
    internal bool Key(Key key) => Key(key, KeyModifiers.None);

    /// <summary>Presses a key with modifiers held.</summary>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers.</param>
    /// <returns>Whether the tree used it.</returns>
    internal bool Key(Key key, KeyModifiers held) => Send(WindowEventKind.KeyDown, 0, 0, (uint)key, held);

    /// <summary>Types text a character at a time.</summary>
    /// <param name="text">The text.</param>
    internal void Type(string text)
    {
        foreach (var character in text)
        {
            _ = Send(WindowEventKind.TextInput, 0, 0, character, KeyModifiers.None);
        }
    }

    /// <summary>Turns the wheel over the window.</summary>
    /// <param name="notches">The notches, positive to scroll up.</param>
    /// <returns>Whether the tree used it.</returns>
    internal bool Wheel(int notches) => Send(WindowEventKind.Scrolled, 0, notches * WindowEvent.ScrollNotch, 0, KeyModifiers.None);

    /// <summary>Turns the wheel with modifiers held.</summary>
    /// <param name="notches">The notches, positive to scroll up.</param>
    /// <param name="held">The modifiers.</param>
    /// <returns>Whether the tree used it.</returns>
    internal bool Wheel(int notches, KeyModifiers held) => Send(WindowEventKind.Scrolled, 0, notches * WindowEvent.ScrollNotch, 0, held);
}
