// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Input;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the keys that read a block list a screenful at a time: Space, Shift with Space, Page Down and Page Up.</summary>
public sealed class BlockListScreenKeysTests
{
    /// <summary>The blocks of a long list.</summary>
    private const int Long = 100;

    /// <summary>The blocks in a group.</summary>
    private const int Group = 10;

    /// <summary>The blocks of a short list, which fits in the view.</summary>
    private const int Short = 2;

    /// <summary>How far, in pixels, the view may be from a screenful away.</summary>
    private const double Tolerance = 1;

    /// <summary>Checks Space scrolls the view by one screenful on the first press, and the current block is the one at the top.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Space_ScrollsOneScreenfulAndTheCurrentBlockFollowsTheTop()
    {
        using var fixture = new BlockListFixture(Long, Group);
        fixture.Driver.Host.Focus(fixture.Pane);
        fixture.Settle();
        var before = fixture.Pane.Scroll.Y;
        var height = fixture.Pane.Scroll.Viewport.Height;

        var taken = fixture.Driver.Key(Key.Space);
        fixture.Settle();

        using (Assert.Multiple())
        {
            await Assert.That(taken).IsTrue();
            await Assert.That(fixture.Pane.Scroll.Y).IsEqualTo(before + height).Within(Tolerance);
            await Assert.That(fixture.List.Current).IsEqualTo(fixture.Content.Flow.IndexAt(fixture.Pane.Scroll.Y));
            await Assert.That(fixture.List.FirstVisible).IsEqualTo(fixture.List.Current);
        }
    }

    /// <summary>Checks Shift with Space goes back by one screenful, as Page Up does.</summary>
    /// <param name="key">The key that goes back.</param>
    /// <param name="held">The modifiers held with it.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Key.Space, KeyModifiers.Shift)]
    [Arguments(Key.PageUp, KeyModifiers.None)]
    public async Task GoingBack_ScrollsOneScreenfulUp(Key key, KeyModifiers held)
    {
        using var fixture = new BlockListFixture(Long, Group);
        fixture.Driver.Host.Focus(fixture.Pane);
        _ = fixture.Driver.Key(Key.Space);
        fixture.Settle();
        _ = fixture.Driver.Key(Key.Space);
        fixture.Settle();
        var before = fixture.Pane.Scroll.Y;
        var height = fixture.Pane.Scroll.Viewport.Height;

        var taken = fixture.Driver.Key(key, held);
        fixture.Settle();

        using (Assert.Multiple())
        {
            await Assert.That(taken).IsTrue();
            await Assert.That(fixture.Pane.Scroll.Y).IsEqualTo(before - height).Within(Tolerance);
            await Assert.That(fixture.List.Current).IsEqualTo(fixture.Content.Flow.IndexAt(fixture.Pane.Scroll.Y));
        }
    }

    /// <summary>Checks Page Down scrolls a screenful on the first press, with no block current before it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PageDown_ScrollsOneScreenfulOnTheFirstPress()
    {
        using var fixture = new BlockListFixture(Long, Group);
        fixture.Driver.Host.Focus(fixture.Pane);
        fixture.Settle();
        var height = fixture.Pane.Scroll.Viewport.Height;

        var taken = fixture.Driver.Key(Key.PageDown);
        fixture.Settle();

        using (Assert.Multiple())
        {
            await Assert.That(taken).IsTrue();
            await Assert.That(fixture.Pane.Scroll.Y).IsEqualTo(height).Within(Tolerance);
            await Assert.That(fixture.List.Current).IsGreaterThan(0);
        }
    }

    /// <summary>Checks a view that cannot move on goes to the last block with Space and back to the first with Shift and Space.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ViewThatCannotMove_GoesToTheEndBlocks()
    {
        using var fixture = new BlockListFixture(Short, Group);
        fixture.Driver.Host.Focus(fixture.Pane);
        fixture.Settle();

        _ = fixture.Driver.Key(Key.Space);
        var last = fixture.List.Current;
        _ = fixture.Driver.Key(Key.Space, KeyModifiers.Shift);

        await Assert.That(last).IsEqualTo(Short - 1);
        await Assert.That(fixture.List.Current).IsEqualTo(0);
    }

    /// <summary>Checks a list with no blocks takes Space and does nothing with it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Space_DoesNothingWithNoBlocks()
    {
        using var fixture = new BlockListFixture(0, Group);
        fixture.Driver.Host.Focus(fixture.Pane);

        var taken = fixture.Driver.Key(Key.Space);

        await Assert.That(taken).IsTrue();
        await Assert.That(fixture.List.Current).IsEqualTo(-1);
    }

    /// <summary>Checks Space with Control held, and Shift with another key, are left to the window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OtherModifiers_AreLeftToTheWindow()
    {
        using var fixture = new BlockListFixture(Long, Group);
        fixture.Driver.Host.Focus(fixture.Pane);

        var control = fixture.Driver.Key(Key.Space, KeyModifiers.Control);
        var shiftDown = fixture.Driver.Key(Key.Down, KeyModifiers.Shift);

        await Assert.That(control).IsFalse();
        await Assert.That(shiftDown).IsFalse();
        await Assert.That(fixture.List.Current).IsEqualTo(-1);
    }
}
