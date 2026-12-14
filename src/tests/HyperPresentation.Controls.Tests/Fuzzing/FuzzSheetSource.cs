// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using CsCheck;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Core.Rendering;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>A source of sheets that answers as generated: now, later, or not at all.</summary>
/// <param name="sheets">The number of sheets.</param>
/// <param name="behaviour">How it answers.</param>
internal sealed class FuzzSheetSource(int sheets, SourceBehaviour behaviour) : ISheetSource
{
    /// <summary>The ways of preparing a sheet.</summary>
    private const int Preparations = 6;

    /// <summary>The ways of drawing a tile.</summary>
    private const int Renderings = 5;

    /// <summary>The side of a sheet.</summary>
    private const int Side = 100;

    /// <summary>The last identifier given.</summary>
    private static int _made;

    /// <summary>The preparations that have not finished.</summary>
    private readonly ConcurrentQueue<Waiting> _waiting = new();

    /// <summary>The sheets that are ready.</summary>
    private readonly ConcurrentDictionary<int, bool> _ready = new();

    /// <summary>Whether it is closed.</summary>
    private volatile bool _closed;

    /// <summary>The sheets asked to be prepared ahead.</summary>
    private int _asked;

    /// <inheritdoc/>
    public int Id { get; } = Interlocked.Increment(ref _made);

    /// <inheritdoc/>
    public int SheetCount => sheets;

    /// <inheritdoc/>
    public bool IsDisposed => _closed;

    /// <inheritdoc/>
    public bool PreparesNeighbours => behaviour.Ahead;

    /// <summary>Gets any way of answering.</summary>
    internal static Gen<SourceBehaviour> Behaviours { get; } = Gen.Select(
        Gen.Int[0, Preparations - 1],
        Gen.Int[0, Renderings - 1],
        Gen.Bool,
        static (prepare, render, ahead) => new SourceBehaviour(prepare, render, ahead));

    /// <summary>Gets how many sheets were asked to be prepared ahead.</summary>
    internal int Asked => Volatile.Read(ref _asked);

    /// <summary>Gets how many preparations are waiting to be finished.</summary>
    internal int Pending => _waiting.Count;

    /// <inheritdoc/>
    public SheetSize SizeOf(int sheet) => new(Side, Side);

    /// <inheritdoc/>
    public IObservable<RxVoid> Prepare(int sheet)
    {
        switch (behaviour.Prepare)
        {
            case 0:
            {
                return Signal.Return(RxVoid.Default);
            }

            case 1 when _ready.ContainsKey(sheet):
            {
                return Signal.Return(RxVoid.Default);
            }

            case 1:
            {
                var later = new Signal<RxVoid>();
                _waiting.Enqueue(new(sheet, later));
                return later;
            }

            case 1 + 1:
            {
                return Signal.Throw<RxVoid>(new IOException("The sheet cannot be read."));
            }

            case 1 + 1 + 1:
            {
                throw new InvalidOperationException("The sheet cannot be opened.");
            }

            case 1 + 1 + 1 + 1:
            {
                return Signal.Silent<RxVoid>();
            }

            default:
            {
                return Signal.Throw<RxVoid>(new InsufficientMemoryException("The sheet is too large."));
            }
        }
    }

    /// <inheritdoc/>
    public bool PrepareAhead(in SheetRender render, CancellationToken cancellationToken)
    {
        _ = Interlocked.Increment(ref _asked);
        return behaviour.Ahead;
    }

    /// <inheritdoc/>
    public bool Render(in SheetRender render, RenderTarget target) => behaviour.Render switch
    {
        0 => true,
        1 => false,
        1 + 1 => throw new IOException("The tile cannot be read."),
        1 + 1 + 1 => throw new ObjectDisposedException(nameof(FuzzSheetSource)),
        _ => throw new OperationCanceledException("The tile is no longer wanted."),
    };

    /// <summary>Finishes every preparation that is waiting.</summary>
    /// <param name="fails">Whether they fail.</param>
    internal void Finish(bool fails)
    {
        while (_waiting.TryDequeue(out var waiting))
        {
            if (fails)
            {
                waiting.Ready.OnError(new IOException("The sheet was lost."));
            }
            else
            {
                _ready[waiting.Sheet] = true;
                waiting.Ready.OnNext(RxVoid.Default);
                waiting.Ready.OnCompleted();
            }
        }
    }

    /// <summary>Closes the source.</summary>
    internal void Close() => _closed = true;

    /// <summary>A preparation that has not finished.</summary>
    /// <param name="Sheet">The sheet.</param>
    /// <param name="Ready">What tells that it is ready.</param>
    private sealed record Waiting(int Sheet, Signal<RxVoid> Ready);
}
