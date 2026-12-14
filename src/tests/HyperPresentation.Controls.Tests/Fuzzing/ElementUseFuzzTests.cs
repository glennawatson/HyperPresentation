// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Conventions;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Names, acts on, keys and rearranges generated elements, and joins and leaves the windows a context wakes.</summary>
public sealed class ElementUseFuzzTests
{
    /// <summary>The most items an element holds.</summary>
    private const int MostItems = 3;

    /// <summary>The number of windows a context picks from.</summary>
    private const int Windows = 3;

    /// <summary>The most steps.</summary>
    private const int MostSteps = 12;

    /// <summary>The largest number a step chooses with.</summary>
    private const int Choices = 100;

    /// <summary>Verifies that any element of these kinds is named and acted on, and takes keys, whatever it holds.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyKind_IsNamedActedOnAndKeyed()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, MostItems], Gen.Int[0, MostItems], Gen.Bool, Gen.Bool, Gen.Int[0, (int)Key.Other]).Sample(
            (kind, items, first, second, key) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var element = Make(kind, items, first, second);
                var acted = ElementKinds.Act(element);
                var named = ElementKinds.NameOf(element);
                using var window = new FakeWindow(Choices, Choices);
                using var column = new Column();
                column.Add(element);
                using var ui = UiWindow.Attach(window, column, new("Kinds", Choices, Choices));
                ui.Draw();
                ui.Host.Focused = element;
                _ = ElementInput.Handle(ui.Host, new(WindowEventKind.KeyDown, 0, 0, (uint)key, 0));
                return element is not Tag || named is not null || acted == (first || second);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that dialog buttons put any defaults in their place, and split views drag at any size.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyButtonsAndSplits_AreArranged()
    {
        var checkedCases = 0;
        var child = Gen.Int[0, 1 + 1];
        Gen.Select(child.Array[0, MostItems + MostItems], Gen.Bool, Gen.Bool, Gen.Int[0, Choices], Gen.Int[0, Choices]).Sample(
            (children, apple, stacked, size, at) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var window = new FakeWindow(Choices, Choices);
                using var column = new Column();
                var buttons = new DialogButtons();
                foreach (var kind in children)
                {
                    buttons.Add(kind == 0 ? new Label { Text = "Note" } : new Button { Text = "Ok", IsDefault = kind == 1 });
                }

                column.Add(buttons);
                var split = new SplitView { IsStacked = stacked, Width = size % Windows, Height = size % Windows };
                split.Add(new Label { Text = "Above" });
                split.Add(new Label { Text = "Below" });
                column.Add(split);
                using var ui = UiWindow.Attach(window, column, new("Arrange", Choices, Choices));
                ui.Host.Conventions = apple ? InputConventions.MacOS : InputConventions.Windows;
                ui.Draw();
                ElementPanels.Drag(ui.Host.Look, split, at, at);
                return buttons.Children.Count == children.Length;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that taking out or moving a child that may not be there, after it was hovered and pressed, leaves the tree consistent.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyChild_IsTakenOutOrLeftAlone()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, MostItems], Gen.Int[-1, MostItems], Gen.Bool, Gen.Bool).Sample(
            (count, pick, move, reader) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var window = new FakeWindow(Choices, Choices);
                using var column = new Column();
                for (var i = 0; i < count; i++)
                {
                    column.Add(new Button { Text = "Child" });
                }

                using var stray = new Button { Text = "Stray" };
                using var ui = UiWindow.Attach(window, column, new("Children", Choices, Choices));
                ui.Draw();
                var chosen = pick < 0 || pick >= count ? stray : column.Children[pick];
                ui.Host.Hovered = chosen;
                ui.Host.Pressed = chosen;
                if (move)
                {
                    Panels.MoveChild(column, chosen, 0);
                }

                var removed = Panels.Remove(column, pick == count ? null : chosen);
                if (!reader)
                {
                    ui.Host.Reader = null;
                }

                ui.Host.Dispose();
                return removed == (pick >= 0 && pick < count);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that joining and leaving in any order keeps at least one window, and only the window thread may wait on work.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyWindows_JoinAndLeave()
    {
        var checkedCases = 0;
        var step = Gen.Select(Gen.Bool, Gen.Int[0, Windows - 1]);
        await step.Array[0, MostSteps].SampleAsync(
            async steps =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                FakeWindow[] windows = [new(1, 1), new(1, 1), new(1, 1)];
                var context = new WindowSynchronizationContext(windows[0]);
                var joined = new HashSet<FakeWindow> { windows[0] };
                var held = true;
                foreach (var (join, index) in steps)
                {
                    if (join)
                    {
                        context.Join(windows[index]);
                        _ = joined.Add(windows[index]);
                    }
                    else
                    {
                        context.Leave(windows[index]);
                        _ = joined.Count > 1 && joined.Remove(windows[index]);
                    }

                    held &= context.WindowCount == joined.Count;
                }

                var ran = 0;
                var refused = false;

                // A thread of its own, never the one the context was made on.
                var other = new Thread(() =>
                {
                    try
                    {
                        context.Send(_ => ran++, null);
                    }
                    catch (NotSupportedException)
                    {
                        refused = true;
                    }
                });
                other.Start();
                var finished = await Condition.MetAsync(() => !other.IsAlive);
                foreach (var window in windows)
                {
                    window.Dispose();
                }

                return held && finished && refused && ran == 0;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Makes an element of a kind.</summary>
    /// <param name="kind">The kind.</param>
    /// <param name="items">How many items it holds.</param>
    /// <param name="first">Its first setting.</param>
    /// <param name="second">Its second setting.</param>
    /// <returns>The element.</returns>
    private static IElement Make(int kind, int items, bool first, bool second)
    {
        var names = Enumerable.Repeat("Item", items).ToArray();
        return kind switch
        {
            0 => new Tag { Text = "Tag", IsCheckable = first, IsRemovable = second },
            1 => new TileView { Tiles = [.. names.Select(static name => new Tile(name, null))], SelectedIndex = first ? 0 : -1 },
            1 + 1 => new SegmentedControl { Items = names },
            _ => new Table { Columns = ["Name"], Rows = [.. names.Select(static name => (IReadOnlyList<string>)[name])], SelectedIndex = first ? 0 : -1 },
        };
    }
}
