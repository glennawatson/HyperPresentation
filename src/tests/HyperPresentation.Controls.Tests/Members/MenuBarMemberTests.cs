// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a menu bar holds its menu titles in a row, and keeps them when input arrives.</summary>
public sealed class MenuBarMemberTests
{
    /// <summary>Verifies that a menu bar runs left to right, does not wrap, and starts empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_IsAHorizontalRowThatDoesNotWrap()
    {
        using var bar = new MenuBar();

        using (Assert.Multiple())
        {
            await Assert.That(bar.Orientation).IsEqualTo(Orientation.Horizontal);
            await Assert.That(bar.Wrap).IsFalse();
            await Assert.That(bar.Children.Count).IsEqualTo(0);
        }
    }

    /// <summary>Verifies that the wrap setting reads back both ways.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Wrap_ReadsBackBothWays()
    {
        using var bar = new MenuBar { Wrap = true };
        var on = bar.Wrap;

        bar.Wrap = false;

        using (Assert.Multiple())
        {
            await Assert.That(on).IsTrue();
            await Assert.That(bar.Wrap).IsFalse();
        }
    }

    /// <summary>Verifies that whatever is added and removed, the bar's children are the ones added and not yet removed, in order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyAddsAndRemoves_KeepTheChildrenInOrder() =>
        await Assert.That(PanelChildrenChecks.FollowAList(static () => new MenuBar())).IsTrue();

    /// <summary>Verifies that keys such as Alt and F10, and any other input, leave every menu attached to the bar.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsEveryMenuInTheBar() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () =>
            {
                var bar = new MenuBar();
                var file = new MenuItem { Text = "File" };
                file.Add(new MenuItem { Text = "Open" });
                bar.Add(file);
                return bar;
            },
            static bar => bar.Children.Count > 0 && bar.Children.All(child => ReferenceEquals(child.Parent, bar)))).IsTrue();
}
