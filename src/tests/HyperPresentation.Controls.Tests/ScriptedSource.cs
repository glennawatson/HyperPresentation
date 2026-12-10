// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Core.Rendering;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Tests;

/// <summary>A sheet source whose preparing and rendering the test scripts, and whose calls it counts.</summary>
/// <param name="sheets">The number of sheets.</param>
internal sealed class ScriptedSource(int sheets) : ISheetSource, IDisposable
{
    /// <summary>The colour a rendered tile gets, as 0xAARRGGBB.</summary>
    internal const uint Ink = 0xFF204060;

    /// <summary>A letter sheet's width in points.</summary>
    private const float LetterWidth = 612;

    /// <summary>A letter sheet's height in points.</summary>
    private const float LetterHeight = 792;

    /// <summary>The most a held render waits, so a test that forgets to release it ends.</summary>
    private const int HoldLimitSeconds = 20;

    /// <summary>The longest a held render waits.</summary>
    private static readonly TimeSpan HoldLimit = TimeSpan.FromSeconds(HoldLimitSeconds);

    /// <summary>The sources made, so each has its own id.</summary>
    private static int _made;

    /// <summary>The offsets of the renders started, in order.</summary>
    private readonly ConcurrentQueue<int> _order = new();

    /// <summary>Set once a held render has started.</summary>
    private readonly ManualResetEventSlim _started = new(false);

    /// <summary>Set to let held renders go.</summary>
    private readonly ManualResetEventSlim _release = new(false);

    /// <summary>The renders started.</summary>
    private int _renders;

    /// <summary>The look-aheads made.</summary>
    private int _aheads;

    /// <summary>The preparations asked for.</summary>
    private int _prepares;

    /// <summary>1 once the source counts as disposed.</summary>
    private int _disposed;

    /// <inheritdoc/>
    public int Id { get; } = Interlocked.Increment(ref _made);

    /// <inheritdoc/>
    public int SheetCount => sheets;

    /// <inheritdoc/>
    public bool IsDisposed => Volatile.Read(ref _disposed) != 0;

    /// <inheritdoc/>
    public bool PreparesNeighbours => PreparesNeighboursNow;

    /// <summary>Gets or sets a value indicating whether the source reports that it prepares neighbours.</summary>
    internal bool PreparesNeighboursNow { get; set; }

    /// <summary>Gets the renders started.</summary>
    internal int Renders => Volatile.Read(ref _renders);

    /// <summary>Gets the look-aheads made.</summary>
    internal int Aheads => Volatile.Read(ref _aheads);

    /// <summary>Gets the preparations asked for.</summary>
    internal int Prepares => Volatile.Read(ref _prepares);

    /// <summary>Gets a value indicating whether a held render has started.</summary>
    internal bool HoldStarted => _started.IsSet;

    /// <summary>Gets the horizontal offsets of the renders started, in the order they started.</summary>
    internal int[] RenderedOffsets => [.. _order];

    /// <summary>Gets or sets the size every sheet reports, or <see langword="null"/> for a letter sheet.</summary>
    internal SheetSize? Size { get; set; }

    /// <summary>Gets or sets the size of each sheet, which wins over <see cref="Size"/> for the sheets it holds.</summary>
    internal IReadOnlyList<SheetSize>? Sizes { get; set; }

    /// <summary>Gets or sets what a render reports; <see langword="false"/> makes the tile fail without a fault.</summary>
    internal bool RenderSucceeds { get; set; } = true;

    /// <summary>Gets or sets what a look-ahead reports.</summary>
    internal bool AheadSucceeds { get; set; }

    /// <summary>Gets or sets what runs as a render starts, on the render thread; it may wait or throw.</summary>
    internal Action<SheetRender>? WhenRendering { get; set; }

    /// <summary>Gets or sets what makes the signal that preparing a sheet gives; the default is ready at once.</summary>
    internal Func<int, IObservable<RxVoid>>? Preparing { get; set; }

    /// <inheritdoc/>
    public SheetSize SizeOf(int sheet) => Sizes is { } sizes && (uint)sheet < (uint)sizes.Count ? sizes[sheet] : Size ?? new(LetterWidth, LetterHeight);

    /// <inheritdoc/>
    public IObservable<RxVoid> Prepare(int sheet)
    {
        _ = Interlocked.Increment(ref _prepares);
        return Preparing?.Invoke(sheet) ?? Signal.Return(RxVoid.Default);
    }

    /// <inheritdoc/>
    public bool PrepareAhead(in SheetRender render, CancellationToken cancellationToken)
    {
        _ = Interlocked.Increment(ref _aheads);
        return AheadSucceeds;
    }

    /// <inheritdoc/>
    public bool Render(in SheetRender render, RenderTarget target)
    {
        _ = Interlocked.Increment(ref _renders);
        _order.Enqueue(render.OffsetX);
        WhenRendering?.Invoke(render);
        if (!RenderSucceeds)
        {
            return false;
        }

        for (var row = 0; row < target.Height; row++)
        {
            var line = target.Pixels.Slice(row * target.Stride, target.Width * sizeof(uint));
            MemoryMarshal.Cast<byte, uint>(line).Fill(Ink);
        }

        return true;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _release.Set();
        _started.Dispose();
        _release.Dispose();
    }

    /// <summary>Makes every render wait, after it has started, until <see cref="Release"/> is called.</summary>
    internal void HoldRenders() =>
        WhenRendering = render =>
        {
            ArgumentOutOfRangeException.ThrowIfNegative(render.OffsetX);
            _started.Set();
            _ = _release.Wait(HoldLimit);
        };

    /// <summary>Lets held renders go.</summary>
    internal void Release() => _release.Set();

    /// <summary>Marks the source as disposed.</summary>
    internal void MarkDisposed() => Volatile.Write(ref _disposed, 1);
}
