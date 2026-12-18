// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks a list's checked rows, choosing and toggling, and what a disabled or out-of-range call does.</summary>
public sealed class ListViewTests
{
    /// <summary>Two rows.</summary>
    private const int Pair = 2;

    /// <summary>Three rows.</summary>
    private const int Three = 3;

    /// <summary>Verifies setting checked rows ignores rows that are not there and null clears them, and toggling signals the checked rows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CheckedIndices_KeepOnlyRealRows()
    {
        var list = new ListView { Items = ["a", "b", "c"], IsMultiSelect = true };
        var told = new List<int>();
        using var watch = list.CheckedIndicesChanged.SubscribeSafe(told.AddRange);

        list.CheckedIndices = [Three, 1, -1, 0];
        int[] kept = [.. list.CheckedIndices];
        list.Toggle(1);
        list.Toggle(Pair);
        list.Toggle(Three);
        list.IsEnabled = false;
        list.Toggle(0);
        list.CheckedIndices = null!;

        await Assert.That(kept).IsEquivalentTo([0, 1]);
        await Assert.That(told).IsEquivalentTo([0, 0, Pair]);
        await Assert.That(list.CheckedIndices.Count).IsEqualTo(0);
    }

    /// <summary>Verifies choosing signals once and refuses a place out of range, the same row and a disabled list, and activating needs a row.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_AndActivate_Signal()
    {
        var list = new ListView { Items = ["a", "b"] };
        var chosen = new List<int>();
        var opened = new List<int>();
        using var watch = list.SelectedIndexChanged.SubscribeSafe(chosen.Add);
        using var watchOpened = list.Activated.SubscribeSafe(opened.Add);

        list.Activate();
        list.Choose(1);
        list.Choose(1);
        list.Choose(-1);
        list.Choose(Three);
        list.Activate();
        list.IsEnabled = false;
        list.Choose(0);
        list.Activate();

        await Assert.That(chosen.Count).IsEqualTo(1);
        await Assert.That(opened.Count).IsEqualTo(1);
    }
}
