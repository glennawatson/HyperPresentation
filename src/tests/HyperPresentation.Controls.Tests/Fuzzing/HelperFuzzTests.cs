// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Binding;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Testing;
using ReactiveUI.Primitives.Disposables;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Fills trees and content slots that follow view models, watches properties that fail, and lists folders that cannot be listed.</summary>
public sealed class HelperFuzzTests
{
    /// <summary>The most steps.</summary>
    private const int MostSteps = 16;

    /// <summary>The kinds of step.</summary>
    private const int Kinds = 6;

    /// <summary>The largest number a step carries.</summary>
    private const int Choices = 40;

    /// <summary>The names of items, one of which makes no view.</summary>
    private static readonly string[] Names = ["one", "two", "broken", "none"];

    /// <summary>Gets one step.</summary>
    private static Gen<Step> Steps { get; } = Gen.Select(Gen.Int[0, Kinds - 1], Gen.Int[0, Choices], static (kind, pick) => new Step(kind, pick));

    /// <summary>Verifies trees and content slots follow whatever they are given, and release what they make.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyChanges_AreFollowed()
    {
        var checkedCases = 0;
        Steps.Array[1, MostSteps].Sample(
            steps =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return Follow(steps);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies a folder that is a file, or is not a path at all, lists nothing, and a root is its own parent.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyUnlistableFolder_ListsNothing()
    {
        var folder = Directory.CreateTempSubdirectory("unlistable-fuzz");
        try
        {
            var file = Path.Combine(folder.FullName, "file");
            await File.WriteAllTextAsync(file, file);
            var checkedCases = 0;
            Gen.Select(Gen.Int[0, 1 + 1], Gen.Char.AlphaNumeric.Array[0, Kinds].Select(string.Concat), Gen.Bool).Sample(
                (way, name, directoriesOnly) =>
                {
                    _ = Interlocked.Increment(ref checkedCases);
                    var root = Path.GetPathRoot(file)!;
                    var listed = way switch
                    {
                        0 => file,
                        1 => name + '\0' + name,
                        _ => Path.Combine(file, name),
                    };
                    return FileDialogPaths.ListEntries(listed, directoriesOnly, null).Count == 0 && FileDialogPaths.ParentOrSelf(root) == root;
                },
                iter: FuzzCounts.Iterations);

            await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
        }
        finally
        {
            folder.Delete(true);
        }
    }

    /// <summary>Takes steps against a tree, a slot and a watched property.</summary>
    /// <param name="steps">The steps.</param>
    /// <returns><see langword="true"/> when the slot held at most one view.</returns>
    private static bool Follow(Step[] steps)
    {
        using var parts = new Parts();
        using var values = new Signal<int>();
        var model = new FuzzModel();
        var watching = new PropertySubscription<FuzzModel, int>(model, nameof(FuzzModel.Value), values, static source => source.Value);
        watching.Start();
        var held = true;
        foreach (var step in steps)
        {
            Refusals.Allow(() => Take(parts, model, step));
            held &= parts.Panel.Children.Count <= 1;
        }

        // A change that arrives after the property is no longer followed reports nothing.
        watching.Dispose();
        watching.OnChanged(model, new(nameof(FuzzModel.Value)));
        return held;
    }

    /// <summary>Takes one step.</summary>
    /// <param name="parts">The tree and the slot.</param>
    /// <param name="model">The watched model.</param>
    /// <param name="step">The step.</param>
    private static void Take(Parts parts, FuzzModel model, Step step)
    {
        var name = Names[step.Pick % Names.Length];
        switch (step.Kind)
        {
            case 0:
            {
                parts.Sources.OnNext(step.Pick % Kinds == 0 ? null : [name, null, "one"]);
                break;
            }

            case 1:
            {
                parts.Selected.OnNext(step.Pick % Kinds == 0 ? null : name);
                _ = parts.Rows.ItemOf(parts.Tree.SelectedNode);
                _ = parts.Rows.ItemOf(null);
                _ = parts.Rows.ItemOf(new("stray"));
                break;
            }

            case 1 + 1:
            {
                parts.Shown.OnNext(name);
                _ = parts.Slot.Root;
                break;
            }

            case 1 + 1 + 1:
            {
                model.Broken = step.Pick % (1 + 1) == 0;
                model.Tell(step.Pick % (1 + 1 + 1) == 0 ? null : nameof(FuzzModel.Value));
                break;
            }

            case 1 + 1 + 1 + 1:
            {
                parts.Rows.Dispose();
                break;
            }

            default:
            {
                parts.Slot.Dispose();
                break;
            }
        }
    }

    /// <summary>A tree and a content slot, and what they follow.</summary>
    private sealed class Parts : IDisposable
    {
        /// <summary>The following of the selection.</summary>
        private readonly IDisposable _following;

        /// <summary>Initializes a new instance of the <see cref="Parts"/> class.</summary>
        internal Parts()
        {
            Rows = ItemTrees.Bind(Tree, Sources, static item => item, static item => item == "one" ? ["two", null] : null, static _ => { });
            _following = Rows.FollowSelection(Selected, static _ => { });
            Slot = ContentViews.Bind(
                Panel,
                Shown,
                static name => name switch
                {
                    "broken" => throw new InvalidOperationException("No view."),
                    "none" => null,
                    _ => new(new Label { Text = name }, new SingleDisposable()),
                },
                static _ => { });
        }

        /// <summary>Gets the tree.</summary>
        internal TreeView Tree { get; } = new();

        /// <summary>Gets the panel the slot fills.</summary>
        internal Column Panel { get; } = new();

        /// <summary>Gets the collections the tree follows.</summary>
        internal Signal<IEnumerable<string?>?> Sources { get; } = new();

        /// <summary>Gets the selections the app makes.</summary>
        internal Signal<string?> Selected { get; } = new();

        /// <summary>Gets what the slot shows.</summary>
        internal Signal<string> Shown { get; } = new();

        /// <summary>Gets the rows of the tree.</summary>
        internal ItemTree<string> Rows { get; }

        /// <summary>Gets the slot.</summary>
        internal ContentViewSlot<string> Slot { get; }

        /// <inheritdoc/>
        public void Dispose()
        {
            _following.Dispose();
            Rows.Dispose();
            Slot.Dispose();
            Sources.Dispose();
            Selected.Dispose();
            Shown.Dispose();
            Tree.Dispose();
            Panel.Dispose();
        }
    }

    /// <summary>One step.</summary>
    /// <param name="Kind">What happens.</param>
    /// <param name="Pick">Chooses a name.</param>
    private sealed record Step(int Kind, int Pick);
}
