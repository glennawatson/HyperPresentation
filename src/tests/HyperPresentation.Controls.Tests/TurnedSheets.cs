// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Core.Input;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Windowing.Windows;
using Microsoft.Extensions.Logging.Abstractions;

namespace HyperPresentation.Controls.Tests;

/// <summary>A sheet view over two plain sheets that shows one at a time, can be turned, and whose pixels tell which sheet they are from.</summary>
internal sealed class TurnedSheets : IDisposable
{
    /// <summary>The side of the frame.</summary>
    internal const int Side = 600;

    /// <summary>The middle of the view, each way.</summary>
    internal const int Middle = Side / 2;

    /// <summary>What a pixel is from when it is neither sheet.</summary>
    internal const int Neither = -1;

    /// <summary>A sheet's side, which at full zoom leaves a margin in the view.</summary>
    private const float SheetSide = 400;

    /// <summary>The bytes the cache may hold.</summary>
    private const long Budget = 64L << 20;

    /// <summary>The frame.</summary>
    private readonly CpuFrame _frame = new(Side, Side);

    /// <summary>The renderer.</summary>
    private readonly SheetRenderer _renderer = new(new CpuSurfaceFactory(), Budget, 1, NullLogger.Instance);

    /// <summary>Initializes a new instance of the <see cref="TurnedSheets"/> class.</summary>
    /// <param name="turn">How it turns.</param>
    internal TurnedSheets(in SheetTurn turn)
    {
        var source = new TintedSource(new(SheetSide, SheetSide), new(SheetSide, SheetSide));
        View = new() { Source = source, Renderer = _renderer, IsPaged = true, Turn = turn, Grow = 1 };
        Host = HostInput.InColumn(_frame, View, Side, Side);
        Host.Time = Clock;
    }

    /// <summary>Gets the clock.</summary>
    internal HandClock Clock { get; } = new();

    /// <summary>Gets the view.</summary>
    internal SheetView View { get; }

    /// <summary>Gets the host.</summary>
    internal ElementHost Host { get; }

    /// <inheritdoc/>
    public void Dispose()
    {
        Host.Dispose();
        _renderer.Dispose();
        _frame.Dispose();
    }

    /// <summary>Draws a frame.</summary>
    internal void Paint()
    {
        using var pass = _frame.Backend.BeginFrame();
        ElementPainter.Paint(pass, Host);
    }

    /// <summary>Waits until both sheets are drawn sharp, then shows the first and turns to the second.</summary>
    /// <returns>Whether both sheets were drawn in time.</returns>
    internal async Task<bool> TurnAsync()
    {
        var areReady = true;
        foreach (var sheet in (int[])[1, 0])
        {
            View.CurrentSheet = sheet;
            areReady &= await Condition.MetAsync(() =>
            {
                Paint();
                Clock.Advance(TimeSpan.FromMinutes(1));
                return View.FrameComplete && !View.Turning.IsRunning && SheetAt(Middle, Middle) == sheet;
            });
        }

        Host.Focus(View);
        _ = ElementInput.Handle(Host, new(WindowEventKind.KeyDown, 0, 0, (uint)Key.PageDown, 0));
        Paint();
        return areReady;
    }

    /// <summary>Gets the sheet a pixel of the frame is from.</summary>
    /// <param name="x">The pixel across.</param>
    /// <param name="y">The pixel down.</param>
    /// <returns>The sheet, or -1 for anything else.</returns>
    internal int SheetAt(int x, int y)
    {
        var pixel = _frame.Pixel(x, y);
        if (pixel == TintedSource.InkOf(0))
        {
            return 0;
        }

        return pixel == TintedSource.InkOf(1) ? 1 : Neither;
    }

    /// <summary>Counts the pixels of the frame that are from a sheet.</summary>
    /// <param name="sheet">The sheet.</param>
    /// <returns>The count.</returns>
    internal int Count(int sheet)
    {
        var count = 0;
        for (var at = 0; at < Side * Side; at++)
        {
            count += SheetAt(at % Side, at / Side) == sheet ? 1 : 0;
        }

        return count;
    }
}
