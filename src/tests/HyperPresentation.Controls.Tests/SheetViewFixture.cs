// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Core.Input;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Windowing.Windows;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace HyperPresentation.Controls.Tests;

/// <summary>A sheet view in a host over a CPU frame, with a scripted source and optionally a renderer, and helpers to paint it and send it input.</summary>
internal sealed class SheetViewFixture : IDisposable
{
    /// <summary>The side of the frame.</summary>
    internal const int Side = 600;

    /// <summary>The bytes the renderer's cache may hold.</summary>
    private const long Budget = 64L << 20;

    /// <summary>The render threads of the renderer.</summary>
    private const int Workers = 2;

    /// <summary>Initializes a new instance of the <see cref="SheetViewFixture"/> class without a renderer.</summary>
    /// <param name="sheets">The sheets of the source.</param>
    internal SheetViewFixture(int sheets)
        : this(sheets, false)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SheetViewFixture"/> class.</summary>
    /// <param name="sheets">The sheets of the source.</param>
    /// <param name="rendered">Whether the view gets a renderer, so its sheets are drawn from tiles.</param>
    internal SheetViewFixture(int sheets, bool rendered)
        : this(sheets, rendered, NullLogger.Instance)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SheetViewFixture"/> class.</summary>
    /// <param name="sheets">The sheets of the source.</param>
    /// <param name="rendered">Whether the view gets a renderer, so its sheets are drawn from tiles.</param>
    /// <param name="logger">Where the renderer logs the failures of its render threads.</param>
    internal SheetViewFixture(int sheets, bool rendered, ILogger logger)
    {
        Frame = new(Side, Side);
        Source = new(sheets);
        Renderer = rendered ? new(new CpuSurfaceFactory(), Budget, Workers, logger) : null;
        View = new() { Source = Source, Renderer = Renderer, Grow = 1 };
        var column = new Column();
        column.Add(View);
        Host = ElementHost.Attach(column, TestLook.For(Frame.Shapes));
        Host.Resize(new(0, 0, Side, Side));
        _ = ElementLayout.Update(Host);
        Paint();
    }

    /// <summary>Gets the frame the view is drawn into.</summary>
    internal CpuFrame Frame { get; }

    /// <summary>Gets the source of the sheets.</summary>
    internal ScriptedSource Source { get; }

    /// <summary>Gets the renderer, or <see langword="null"/> when the view draws papers only.</summary>
    internal SheetRenderer? Renderer { get; }

    /// <summary>Gets the view.</summary>
    internal SheetView View { get; }

    /// <summary>Gets the host.</summary>
    internal ElementHost Host { get; }

    /// <inheritdoc/>
    public void Dispose()
    {
        Host.Dispose();
        Renderer?.Dispose();
        Source.Dispose();
        Frame.Dispose();
    }

    /// <summary>Draws a frame.</summary>
    internal void Paint()
    {
        using var pass = Frame.Backend.BeginFrame();
        ElementPainter.Paint(pass, Host);
    }

    /// <summary>Draws frames until a condition holds or the wait runs out, giving the render threads time between frames.</summary>
    /// <param name="holds">The condition, looked at after each frame.</param>
    /// <returns>Whether it held in time.</returns>
    internal async Task<bool> PaintUntilAsync(Func<bool> holds)
    {
        ArgumentNullException.ThrowIfNull(holds);
        return await Condition.MetAsync(() =>
        {
            Paint();
            return holds();
        });
    }

    /// <summary>Sends an event to the host's input.</summary>
    /// <param name="kind">The kind.</param>
    /// <param name="x">The x.</param>
    /// <param name="y">The y.</param>
    /// <param name="code">The key or button.</param>
    /// <param name="held">The modifiers held.</param>
    /// <returns>Whether the input used the event.</returns>
    internal bool Send(WindowEventKind kind, int x, int y, uint code, KeyModifiers held) =>
        ElementInput.Handle(Host, new(kind, x, y, code, (uint)held));

    /// <summary>Presses a key in the focused view.</summary>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers held.</param>
    /// <returns>Whether the input used the key.</returns>
    internal bool Press(Key key, KeyModifiers held) => Send(WindowEventKind.KeyDown, 0, 0, (uint)key, held);

    /// <summary>Moves the pointer.</summary>
    /// <param name="x">The x.</param>
    /// <param name="y">The y.</param>
    /// <returns>Whether the input used the move.</returns>
    internal bool Move(int x, int y) => Send(WindowEventKind.PointerMoved, x, y, 0, KeyModifiers.None);

    /// <summary>Presses the left button.</summary>
    /// <param name="x">The x.</param>
    /// <param name="y">The y.</param>
    /// <returns>Whether the input used the press.</returns>
    internal bool Down(int x, int y) => Send(WindowEventKind.PointerDown, x, y, (uint)PointerButtons.Left, KeyModifiers.None);

    /// <summary>Releases the left button.</summary>
    /// <param name="x">The x.</param>
    /// <param name="y">The y.</param>
    /// <returns>Whether the input used the release.</returns>
    internal bool Up(int x, int y) => Send(WindowEventKind.PointerUp, x, y, (uint)PointerButtons.Left, KeyModifiers.None);

    /// <summary>Turns the wheel over the middle of the view.</summary>
    /// <param name="notches">The notches, negative to scroll down.</param>
    /// <param name="held">The modifiers held.</param>
    /// <returns>Whether the input used the wheel.</returns>
    internal bool Wheel(int notches, KeyModifiers held)
    {
        _ = Move(Side >> 1, Side >> 1);
        return Send(WindowEventKind.Scrolled, 0, notches * WindowEvent.ScrollNotch, 0, held);
    }
}
