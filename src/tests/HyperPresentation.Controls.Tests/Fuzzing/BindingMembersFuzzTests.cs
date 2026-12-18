// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Binding;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Layouts;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Fuzzes the state the binding helpers keep: <see cref="BindingPaths"/>, <see cref="CommandLink"/>, the slots, lists, trees and subscriptions.</summary>
public sealed class BindingMembersFuzzTests
{
    /// <summary>The most steps in a case.</summary>
    private const int MostSteps = 16;

    /// <summary>The distinct items, commands and models steps pick from.</summary>
    private const int Picks = 4;

    /// <summary>The helpers that hold a source.</summary>
    private const int Holders = 3;

    /// <summary>Gets the picks of a case, where a pick past the last is nothing.</summary>
    private static Gen<int[]> Steps { get; } = Gen.Int[0, Picks].Array[1, MostSteps];

    /// <summary>Verifies that a write reaches only an owner that is there.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Write_AnyOwnerAndValue_ReachesOnlyAnOwnerThatIsThere()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Bool, Gen.Int).Sample(
            (there, value) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var written = new List<int>();
                BindingPaths.Write(there ? written : null, value, static (owner, next) => owner.Add(next));
                return there ? written is [var only] && only == value : written.Count == 0;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a command link holds the last command followed and parameter chosen, and enables its element as the command says.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task CommandLink_AnySteps_HoldsTheLastCommandAndParameter()
    {
        var checkedCases = 0;
        Gen.Select(Steps, Steps).Sample(
            (commands, parameters) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                TestCommand<string>[] made = [.. Enumerable.Range(0, Picks).Select(static _ => new TestCommand<string>())];
                using var button = new Button();
                var link = new CommandLink(button, static _ => { });
                TestCommand<string>? command = null;
                object? parameter = null;
                for (var i = 0; i < commands.Length; i++)
                {
                    command = commands[i] == Picks ? null : made[commands[i]];
                    link.Follow(command);
                    parameter = parameters[i % parameters.Length];
                    link.Choose(parameter);
                    if (command is not null)
                    {
                        command.CanRun = int.IsEvenInteger(i);
                    }

                    link.Refresh();
                    if (link.Command != command || !Equals(link.Parameter, parameter) || button.IsEnabled != (command?.CanRun ?? false))
                    {
                        return false;
                    }
                }

                link.Dispose();
                return link.Command is null && Array.TrueForAll(made, static one => !one.IsFollowed);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a slot holds the view of the last model shown, and that disposing it takes the view and source away.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Slot_AnyModels_HoldsTheViewOfTheLast()
    {
        var checkedCases = 0;
        Steps.Sample(
            picks =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var panel = new Column();
                var released = new int[1];
                var slot = new ContentViewSlot<string>(panel, static model => new BoundView(new Label { Text = model }, new MultipleDisposable()), static _ => { });
                slot.Source = Scope.Create(released, static count => count[0]++);
                foreach (var pick in picks)
                {
                    var model = pick == Picks ? null : $"model{pick}";
                    slot.Show(model);
                    if (slot.Current != model || (slot.Root as Label)?.Text != model || panel.Children.Count != (model is null ? 0 : 1) || slot.Source is null)
                    {
                        return false;
                    }
                }

                slot.Dispose();
                return slot.Root is null && slot.Current is null && slot.Source is null && released[0] == 1 && panel.Children.Count == 0;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a registration holds the source set on it until disposed, and a dialog frame holds any element.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task RegistrationAndFrame_AnyElement_HoldWhatTheyAreGiven()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Bool, Gen.String).Sample(
            (dialog, text) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var released = new int[1];
                var registration = new InteractionRegistration<string>(static _ => new MultipleDisposable(), static _ => { });
                registration.Source = Scope.Create(released, static count => count[0]++);
                registration.Answer(text);
                var held = registration.Source is not null && ReferenceEquals(registration.Current, text);
                registration.Dispose();

                IElement root = dialog ? new Dialog() : new Label { Text = text };
                var frame = DialogViews.Frame(root);
                var framed = dialog ? ReferenceEquals(frame, root) : frame.Children is [var only] && ReferenceEquals(only, root);
                return held && registration.Source is null && released[0] == 1 && framed;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that the lists and the tree find their items, keep their source until disposed, and empty on a reset to nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Lists_AnyItems_FindThemAndReleaseTheirSources()
    {
        var checkedCases = 0;
        Gen.Select(Steps, Gen.Int[0, Picks]).Sample(
            (picks, asked) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                string?[] items = [.. picks.Select(static pick => pick == Picks ? null : $"item{pick}")];
                List<string> kept = [.. items.OfType<string>()];
                var wanted = $"item{asked}";
                var released = new int[1];
                using var box = new ListView();
                var rows = new ItemList<string>(box, static item => item);
                using var panel = new Column();
                var views = new ItemViewList<string?>(panel, static item => new(new Label { Text = item ?? string.Empty }, new MultipleDisposable()), static _ => { });
                using var view = new TreeView();
                var tree = new ItemTree<string>(view, static item => item, static _ => null);
                rows.Source = Scope.Create(released, static count => count[0]++);
                views.Source = Scope.Create(released, static count => count[0]++);
                tree.Source = Scope.Create(released, static count => count[0]++);
                rows.Reset(items);
                views.Reset(items);
                tree.Reset(items);
                var found = rows.IndexOf(wanted) == kept.IndexOf(wanted) && rows.IndexOf(null) == -1 && views.IndexOf(wanted) == Array.IndexOf(items, wanted)
                    && tree.Count == kept.Count;
                tree.Reset(null);
                var emptied = tree.Count == 0 && view.Roots.Count == 0 && rows.Source is not null && views.Source is not null && tree.Source is not null;
                rows.Dispose();
                views.Dispose();
                tree.Dispose();
                return found && emptied && rows.Source is null && views.Source is null && tree.Source is null && released[0] == Holders;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a subscription names its source and property, follows only between its start and disposal, and reports only its own property.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Subscription_AnyNames_ReportsOnlyItsProperty()
    {
        var checkedCases = 0;
        string?[] names = [nameof(FuzzModel.Value), "Other", string.Empty, null];
        Gen.Select(Gen.Int[0, names.Length - 1], Gen.String).Sample(
            (at, other) =>
            {
                var named = names[at];
                _ = Interlocked.Increment(ref checkedCases);
                var model = new FuzzModel();
                var reports = 0;
                using var values = new Signal<int>();
                using var counting = values.SubscribeSafe(_ => reports++);
                var watching = new PropertySubscription<FuzzModel, int>(model, nameof(FuzzModel.Value), values, static source => source.Value);
                var idle = !watching.IsFollowing && watching.Source == model && watching.PropertyName == nameof(FuzzModel.Value);
                watching.Start();
                model.Tell(named);
                model.Tell(other);
                var covered = 1 + (Covers(named) ? 1 : 0) + (Covers(other) ? 1 : 0);
                var followed = watching.IsFollowing && reports == covered;
                watching.Dispose();
                model.Tell(nameof(FuzzModel.Value));
                return idle && followed && !watching.IsFollowing && reports == covered;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Tells whether a change of a name covers the watched property: its own name, or none for every property.</summary>
    /// <param name="name">The name told.</param>
    /// <returns>Whether it does.</returns>
    private static bool Covers(string? name) => string.IsNullOrEmpty(name) || name == nameof(FuzzModel.Value);
}
