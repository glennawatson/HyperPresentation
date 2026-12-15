// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Sheets;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Tests;

/// <summary>Waits for a scheduler's one render thread to reach a point a test can rely on.</summary>
internal static class RenderThread
{
    /// <summary>The side of the tile asked for, and its scale.</summary>
    private const int Side = 1;

    /// <summary>
    /// Waits until the render thread has moved on from the preparations it has started. A page's signal has its listener before
    /// the call that subscribes it returns, and a page that becomes ready before then counts as ready at once. The thread takes
    /// a later tile only after that call has returned.
    /// </summary>
    /// <param name="scheduler">The scheduler, with one render thread, already preparing what the test waits on.</param>
    /// <param name="barrier">A source of its own, whose page never becomes ready.</param>
    /// <returns>Whether the thread moved on in time.</returns>
    internal static async Task<bool> MovedOnAsync(RenderScheduler scheduler, ScriptedSource barrier)
    {
        barrier.Preparing = static _ => new Signal<RxVoid>();
        var client = new RenderClient();
        _ = scheduler.Request(
            new(
                new TileKey(barrier.Id, 0, Side, 0, 0, 0),
                barrier,
                new SheetRender(0, 1, 0, 0),
                Side,
                Side,
                RenderPriority.Visible,
                client,
                client.Generation,
                SheetTone.None));
        return await Condition.MetAsync(() => barrier.Prepares == 1);
    }
}
