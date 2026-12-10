// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the rows of an open menu with and without a Back row.</summary>
public sealed class OpenMenuTests
{
    /// <summary>Verifies that a Back row comes first and moves the menu's own rows down by one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task At_PutsTheBackRowFirst()
    {
        var item = new MenuItem { Text = "Open" };
        var menu = new Menu();
        menu.Add(item);
        var back = new MenuItem { Text = "Back" };
        var plain = new OpenMenu(menu, default, null);
        var replaced = new OpenMenu(menu, default, back);

        await Assert.That(plain.At(0)).IsSameReferenceAs(item);
        await Assert.That(replaced.At(0)).IsSameReferenceAs(back);
        await Assert.That(replaced.At(1)).IsSameReferenceAs(item);
        await Assert.That(replaced.Count).IsEqualTo(plain.Count + 1);
    }
}
