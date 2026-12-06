// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Sheets;
using HyperPresentation.Core.Rendering;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks what a sheet source does when it overrides none of the optional members of <see cref="ISheetSource"/>.</summary>
public sealed class SheetSourceDefaultsTests
{
    /// <summary>Verifies that a plain source prepares nothing: it is ready at once and looks ahead at nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PlainSource_IsReadyAtOnceAndPreparesNoNeighbours()
    {
        var ready = new int[1];
        using var seen = Prepare(new PlainSource(), 0).SubscribeSafe(_ => Interlocked.Increment(ref ready[0]));

        await Assert.That(PreparesNeighbours(new PlainSource())).IsFalse();
        await Assert.That(ready[0]).IsEqualTo(1);
        await Assert.That(PrepareAhead(new PlainSource())).IsFalse();
    }

    /// <summary>Asks a source to prepare a sheet through the interface, as its callers do.</summary>
    /// <param name="source">The source.</param>
    /// <param name="sheet">The sheet.</param>
    /// <returns>The signal that ends when the sheet is ready.</returns>
    private static IObservable<RxVoid> Prepare(ISheetSource source, int sheet) => source.Prepare(sheet);

    /// <summary>Asks a source whether it prepares neighbours through the interface.</summary>
    /// <param name="source">The source.</param>
    /// <returns>Whether it does.</returns>
    private static bool PreparesNeighbours(ISheetSource source) => source.PreparesNeighbours;

    /// <summary>Asks a source to look ahead through the interface.</summary>
    /// <param name="source">The source.</param>
    /// <returns>What the look-ahead reports.</returns>
    private static bool PrepareAhead(ISheetSource source) => source.PrepareAhead(new(0, 1, 0, 0), CancellationToken.None);

    /// <summary>A source that overrides nothing optional.</summary>
    private sealed class PlainSource : ISheetSource
    {
        /// <inheritdoc/>
        public int Id => 1;

        /// <inheritdoc/>
        public int SheetCount => 1;

        /// <inheritdoc/>
        public bool IsDisposed => false;

        /// <inheritdoc/>
        public SheetSize SizeOf(int sheet) => new(1, 1);

        /// <inheritdoc/>
        public bool Render(in SheetRender render, RenderTarget target) => false;
    }
}
