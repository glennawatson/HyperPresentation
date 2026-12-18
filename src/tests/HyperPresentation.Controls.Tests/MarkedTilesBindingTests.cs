// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Tests.Layouts;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the class the generator writes from MarkedTilesView.ui.json: checking tiles switched on and the checks bound both ways.</summary>
public sealed class MarkedTilesBindingTests
{
    /// <summary>The tiles of the view.</summary>
    private const int Count = 6;

    /// <summary>The first tile the tests mark.</summary>
    private const int First = 1;

    /// <summary>The second tile the tests mark.</summary>
    private const int Second = 2;

    /// <summary>The third tile the tests mark.</summary>
    private const int Third = 3;

    /// <summary>Verifies that the view model switches check boxes on and off.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsMultiSelect_FollowsTheViewModel()
    {
        var view = new MarkedTilesView();
        using var content = view.Content;
        var model = new MarkedTilesViewModel();
        using var bindings = view.Bind(model);

        var off = view.Tiles.IsMultiSelect;
        model.CanMark = true;
        var on = view.Tiles.IsMultiSelect;

        await Assert.That(off).IsFalse();
        await Assert.That(on).IsTrue();
    }

    /// <summary>
    /// Verifies that the user's checks reach the view model, the view model's reach the view without being signalled back, and
    /// replacing the tiles with a list of the same length changes neither.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CheckedIndices_GoBothWaysAndOnlyTheUsersChangesSignal()
    {
        var view = new MarkedTilesView();
        using var content = view.Content;
        var model = new MarkedTilesViewModel { CanMark = true };
        var signals = 0;
        using var bindings = view.Bind(model);
        using var watch = view.Tiles.CheckedIndicesChanged.SubscribeSafe(_ => signals++);
        view.Tiles.Tiles = CheckableTiles.Make(Count, 0);

        view.Tiles.Toggle(First);
        var written = model.Marked;
        var signalsAfterUser = signals;
        model.Marked = [Second, Third];
        var read = view.Tiles.CheckedIndices;
        view.Tiles.Tiles = CheckableTiles.Make(Count, Count);

        await Assert.That(written).IsEquivalentTo([First]);
        await Assert.That(signalsAfterUser).IsEqualTo(1);
        await Assert.That(read).IsEquivalentTo([Second, Third]);
        await Assert.That(signals).IsEqualTo(1);
        await Assert.That(view.Tiles.CheckedIndices).IsEquivalentTo([Second, Third]);
        await Assert.That(model.Marked).IsEquivalentTo([Second, Third]);
    }
}
