// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Tests.Layouts;
using HyperPresentation.Core.Input;
using HyperPresentation.Text;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the class the generator writes from BlockListView.ui.json: the typography written in the layout, and the text, highlights and positions bound to a view model.</summary>
public sealed class BlockListBindingTests
{
    /// <summary>The blocks of the text.</summary>
    private const int Long = 100;

    /// <summary>The blocks in a group.</summary>
    private const int Group = 10;

    /// <summary>A block part way down.</summary>
    private const int Middle = 40;

    /// <summary>The width of the window.</summary>
    private const int Width = 520;

    /// <summary>The height of the window.</summary>
    private const int Height = 320;

    /// <summary>The most characters a line holds.</summary>
    private const int Measure = 66;

    /// <summary>The line spacing the layout writes.</summary>
    private const double Lines = 1.6;

    /// <summary>The text size the layout writes.</summary>
    private const double Size = 16;

    /// <summary>How far the layout fades the blocks that are not current.</summary>
    private const double Faded = 0.6;

    /// <summary>The frames drawn to let loaded groups arrive and the view settle.</summary>
    private const int Settling = 4;

    /// <summary>The paper colour the layout writes.</summary>
    private const uint Paper = 0xFFF8F0E0;

    /// <summary>Verifies the layout's typography and name reach the list.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Layout_SetsTheTypography()
    {
        var view = new BlockListView();
        using var content = view.Content;

        await Assert.That(view.Text.FontFamily).IsEqualTo(TextFamily.Serif);
        await Assert.That(view.Text.FontSize).IsEqualTo(Size);
        await Assert.That(view.Text.LineSpacing).IsEqualTo(Lines);
        await Assert.That(view.Text.MaxLineChars).IsEqualTo(Measure);
        await Assert.That(view.Text.Paper).IsEqualTo(Paper);
        await Assert.That(view.Text.Dimming).IsEqualTo(Faded);
        await Assert.That(view.Text.Label).IsEqualTo("Chapter one");
    }

    /// <summary>Verifies the source and the highlights follow the view model.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SourceAndHighlights_FollowTheViewModel()
    {
        var view = new BlockListView();
        using var content = view.Content;
        var model = new BlockListViewModel();
        using var bindings = view.Bind(model);

        model.Text = BlockSamples.Source(Long, Group);
        model.Matches = BlockSamples.Highlights();

        await Assert.That(view.Text.Count).IsEqualTo(Long);
        await Assert.That(view.Text.Highlights.Count).IsEqualTo(BlockSamples.Highlights().Length);
    }

    /// <summary>Verifies the user's moves reach the view model, the view model's reach the list without a signal back, and a chosen block runs the method.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Positions_GoBothWaysAndChoicesRunTheMethod()
    {
        var view = new BlockListView();
        var model = new BlockListViewModel { Text = BlockSamples.Source(Long, Group) };
        using var bindings = view.Bind(model);
        using var driver = new ElementDriver(view.Content, Width, Height);
        driver.Host.Focus(view.Text.Children[0]);
        Settle(driver);

        _ = driver.Key(Key.Down);
        var current = model.Selected;
        _ = driver.Key(Key.Enter);
        model.Position = Middle;
        Settle(driver);

        model.Selected = Middle + 1;

        await Assert.That(current).IsEqualTo(0);
        await Assert.That(model.Opened).IsEquivalentTo([0]);
        await Assert.That(view.Text.FirstVisible).IsEqualTo(Middle);
        await Assert.That(view.Text.Current).IsEqualTo(Middle + 1);
        await Assert.That(model.Position).IsEqualTo(Middle);
    }

    /// <summary>Draws frames until the groups the list asked for have arrived and been measured.</summary>
    /// <param name="driver">The window.</param>
    private static void Settle(ElementDriver driver)
    {
        for (var i = 0; i < Settling; i++)
        {
            driver.Paint();
        }
    }
}
