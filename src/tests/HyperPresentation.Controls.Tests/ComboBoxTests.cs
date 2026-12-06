// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks a combo box's items, choosing and the text it shows.</summary>
public sealed class ComboBoxTests
{
    /// <summary>Three items.</summary>
    private const int Three = 3;

    /// <summary>Verifies choosing signals once, and refuses a place out of range, the same item and a disabled box.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_SignalsChangesOnly()
    {
        var combo = new ComboBox { Items = ["a", "b"] };
        var chosen = new List<int>();
        using var watch = combo.SelectionChanged.SubscribeSafe(chosen.Add);

        combo.Choose(1);
        combo.Choose(1);
        combo.Choose(-1);
        combo.Choose(Three);
        combo.IsEnabled = false;
        combo.Choose(0);

        await Assert.That(chosen.Count).IsEqualTo(1);
        await Assert.That(combo.SelectedText).IsEqualTo("b");
    }

    /// <summary>Verifies replacing the items keeps the choice in range, null clears them, and the text is empty when nothing is chosen.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Items_KeepTheChoiceInRange()
    {
        var combo = new ComboBox { Items = ["a", "b", "c"] };

        combo.SelectedIndex = Three;
        var clamped = combo.SelectedIndex;
        combo.Items = ["a"];
        var kept = combo.SelectedIndex;
        combo.Items = null!;
        combo.SelectedIndex = -Three;

        await Assert.That(clamped).IsEqualTo(Three - 1);
        await Assert.That(kept).IsEqualTo(0);
        await Assert.That(combo.SelectedText).IsEmpty();
        await Assert.That(combo.SelectedIndex).IsEqualTo(-1);
    }
}
