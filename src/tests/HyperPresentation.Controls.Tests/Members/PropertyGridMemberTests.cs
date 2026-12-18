// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a property grid builds one set of editors for the properties it is given, and reports the edits the user makes.</summary>
public sealed class PropertyGridMemberTests
{
    /// <summary>The most properties the fuzz test makes.</summary>
    private const int MostProperties = 6;

    /// <summary>The number of categories the fuzz test uses.</summary>
    private const int Categories = 3;

    /// <summary>The most times the fuzz test replaces the properties.</summary>
    private const int MostReplacements = 4;

    /// <summary>The category of the example properties.</summary>
    private const string General = "General";

    /// <summary>The name of the first example property.</summary>
    private const string Title = "Title";

    /// <summary>The name of the second example property.</summary>
    private const string Pages = "Pages";

    /// <summary>Verifies that a grid with no properties has no editors.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_HasNoEditors()
    {
        using var grid = new PropertyGrid();

        using (Assert.Multiple())
        {
            await Assert.That(grid.Properties.Count).IsEqualTo(0);
            await Assert.That(grid.Children.Count).IsEqualTo(0);
        }
    }

    /// <summary>Verifies that giving properties builds editors, and giving none again, or null, takes them away.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Properties_BuildEditors_AndNullTakesThemAway()
    {
        using var grid = new PropertyGrid { Properties = [new(General, Title, PropertyKind.Text, "Report", [], false)] };
        var built = ((IPanel)grid.Children[0]).Children.Count;

        grid.Properties = null!;

        using (Assert.Multiple())
        {
            await Assert.That(built).IsGreaterThan(0);
            await Assert.That(grid.Children.Count).IsEqualTo(1);
            await Assert.That(((IPanel)grid.Children[0]).Children.Count).IsEqualTo(0);
        }
    }

    /// <summary>Verifies that every edit reported reaches the watchers in order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Report_SignalsEachEditInOrder()
    {
        using var grid = new PropertyGrid();
        var seen = new List<PropertyEdit>();
        using var watch = grid.Edited.SubscribeSafe(seen.Add);

        grid.Report(new(Title, "One"));
        grid.Report(new(Title, "Two"));

        await Assert.That(seen).IsEquivalentTo([new PropertyEdit(Title, "One"), new PropertyEdit(Title, "Two")]);
    }

    /// <summary>Verifies that after replacing the properties any number of times, the grid has the same editors as one built straight from the last list.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyReplacements_LeaveTheSameEditorsAsAFreshGrid()
    {
        var property = Gen.Select(
            Gen.Int[0, Categories - 1],
            Gen.Enum<PropertyKind>(),
            Gen.Bool,
            static (category, kind, readOnly) => new PropertyItem($"Category {category}", $"Name {category}{kind}", kind, "value", ["first", "second"], readOnly));
        var cases = 0;
        property.Array[0, MostProperties].Array[1, MostReplacements].Sample(
            replacements =>
            {
                _ = Interlocked.Increment(ref cases);
                using var reused = new PropertyGrid();
                foreach (var replacement in replacements)
                {
                    reused.Properties = replacement;
                }

                using var fresh = new PropertyGrid { Properties = replacements[^1] };
                return reused.Children.Count == fresh.Children.Count && reused.EditorWatches.Count == fresh.EditorWatches.Count;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that input keeps every editor attached to the grid.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsEveryEditorInTheGrid() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new PropertyGrid { Properties = [new(General, Title, PropertyKind.Text, "Report", [], false), new(General, Pages, PropertyKind.Number, "3", [], false)] },
            static grid => grid.Children.Count > 0 && grid.Children.All(child => ReferenceEquals(child.Parent, grid)))).IsTrue();
}
