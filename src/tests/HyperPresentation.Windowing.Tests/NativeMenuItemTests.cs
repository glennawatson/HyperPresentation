// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks the value behaviour of a native menu item: equality over every part, copying with a change, text, deconstruction and the shared separator.</summary>
public sealed class NativeMenuItemTests
{
    /// <summary>The shortcut of the items the tests make.</summary>
    private const string Shortcut = "Ctrl+O";

    /// <summary>Verifies that a copy is equal and a change to any one part makes it different.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Equality_CoversEveryPart()
    {
        var item = new NativeMenuItem("Open", Shortcut, true, false, false, [], null);
        NativeMenuItem[] changed =
        [
            item with { Title = "Close" },
            item with { Shortcut = null },
            item with { IsEnabled = false },
            item with { IsChecked = true },
            item with { IsSeparator = true },
            item with { Children = [NativeMenuItem.Separator] },
            item with { Run = static () => { } },
        ];

        await Assert.That(item == (item with { })).IsTrue();
        await Assert.That(item.Equals((object)(item with { }))).IsTrue();
        await Assert.That(item.GetHashCode()).IsEqualTo((item with { }).GetHashCode());
        await Assert.That(Array.TrueForAll(changed, other => other != item && !other.Equals(item))).IsTrue();
        await Assert.That(item.Equals(new object())).IsFalse();
    }

    /// <summary>Verifies the text, the parts and the shared separator.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ToStringAndDeconstruct_ShowTheParts()
    {
        var item = new NativeMenuItem("Open", Shortcut, true, false, false, [], null);

        var (title, shortcut, enabled, isChecked, separator, children, run) = item;

        await Assert.That(item.ToString()).Contains("Open");
        await Assert.That(title).IsEqualTo("Open");
        await Assert.That(shortcut).IsEqualTo(Shortcut);
        await Assert.That(enabled).IsTrue();
        await Assert.That(isChecked).IsFalse();
        await Assert.That(separator).IsFalse();
        await Assert.That(children).IsEmpty();
        await Assert.That(run is null).IsTrue();
        await Assert.That(NativeMenuItem.Separator.IsSeparator).IsTrue();
    }
}
