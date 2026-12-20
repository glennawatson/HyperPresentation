// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using CsCheck;
using HyperPresentation.Controls.Binding;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>
/// Checks a list view bound to a collection of items against the collection: one row per item, in order, through any changes,
/// the selected item's row kept selected, and a command run with the item of each row opened.
/// </summary>
public sealed class ItemListFuzzTests
{
    /// <summary>The most steps in a case.</summary>
    private const int MostSteps = 24;

    /// <summary>The item the command refuses.</summary>
    private const string Refused = "refused";

    /// <summary>The item the command runs with.</summary>
    private const string Opened = "opened";

    /// <summary>Gets the collection steps.</summary>
    private static Gen<CollectionStep[]> Steps { get; } =
        Gen.Select(Gen.Enum<CollectionChange>(), Gen.Int[0, MostSteps], Gen.Int[0, MostSteps], static (kind, first, second) => new CollectionStep(kind, first, second)).Array[0, MostSteps];

    /// <summary>Verifies that the rows always match the collection and the selected item's row stays selected.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Rows_MatchTheCollection()
    {
        var cases = 0;
        Gen.Select(Steps, Gen.Int[0, MostSteps], Gen.Bool, static (steps, pick, onComboBox) => new ListCase(steps, pick, onComboBox)).Sample(
            shape =>
            {
                _ = Interlocked.Increment(ref cases);
                return RowsHold(shape);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that opening a row runs the latest command with its item when it can run, and that disposal empties the list.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Opening_RunsTheCommand()
    {
        using var view = new ListView();
        using var commands = new Signal<ICommand?>();
        var failures = new List<Exception>();
        var rows = ItemLists.Bind(view, Signal.Return<IEnumerable<string?>?>([Opened, null, Refused]), static item => item, failures.Add);
        var command = new RecordingCommand(Refused);
        using (rows.FollowActivation(commands, failures.Add))
        {
            view.Choose(0);
            view.Activate();
            commands.OnNext(command);
            view.Activate();
            view.Choose(1);
            view.Activate();
            commands.OnError(new InvalidOperationException("commands failed"));
        }

        var shown = view.Items.Count;
        rows.Dispose();
        rows.Dispose();

        await Assert.That(shown).IsEqualTo(1 + 1);
        await Assert.That(command.Ran.Count).IsEqualTo(1);
        await Assert.That(command.Ran[0]).IsEqualTo(Opened);
        await Assert.That(rows.ItemAt(-1)).IsNull();
        await Assert.That(rows.IndexOf(null)).IsEqualTo(-1);
        await Assert.That(rows.Count).IsEqualTo(0);
        await Assert.That(view.Items.Count).IsEqualTo(0);
        await Assert.That(failures.Count).IsEqualTo(1);
    }

    /// <summary>Verifies that a command is asked and run with what the rows are told to give it, such as nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Opening_GivesTheCommandWhatItTakes()
    {
        using var view = new ListView();
        var failures = new List<Exception>();
        using var rows = ItemLists.Bind(view, Signal.Return<IEnumerable<string?>?>([Opened]), static item => item, failures.Add);
        var command = new RecordingCommand(Refused);
        using (rows.FollowActivation(Signal.Return<ICommand?>(command), static _ => null, failures.Add))
        {
            view.Choose(0);
            view.Activate();
        }

        await Assert.That(command.Ran.Count).IsEqualTo(1);
        await Assert.That(command.Ran[0]).IsNull();
        await Assert.That(failures.Count).IsEqualTo(0);
    }

    /// <summary>Verifies that opening a row gives its item to the method, and that a row with no item gives nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Opening_GivesTheItemToTheMethod()
    {
        using var view = new ListView();
        var failures = new List<Exception>();
        var opened = new List<string>();
        using var rows = ItemLists.Bind(view, Signal.Return<IEnumerable<string?>?>([Opened, null, Refused]), static item => item, failures.Add);
        using (rows.FollowActivation(opened.Add, failures.Add))
        {
            view.Choose(0);
            view.Activate();
            view.Choose(1);
            view.Activate();
        }

        view.Choose(0);
        view.Activate();

        await Assert.That(opened).IsEquivalentTo([Opened, Refused]);
        await Assert.That(failures.Count).IsEqualTo(0);
    }

    /// <summary>Verifies that a combo box's rows are chosen but never opened, so following opened rows is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ComboBoxRows_CannotBeOpened()
    {
        using var box = new ComboBox();
        using var commands = new Signal<ICommand?>();
        var failures = new List<Exception>();
        using var rows = ItemLists.Bind(box, Signal.Return<IEnumerable<string?>?>([Opened, Refused]), static item => item, failures.Add);

        await Assert.That(box.Items.Count).IsEqualTo(1 + 1);
        await Assert.That(() => rows.FollowActivation(commands, failures.Add)).Throws<InvalidOperationException>();
        await Assert.That(() => rows.FollowActivation(static _ => { }, failures.Add)).Throws<InvalidOperationException>();
        await Assert.That(failures.Count).IsEqualTo(0);
    }

    /// <summary>Makes the element that shows a case's rows.</summary>
    /// <param name="onComboBox">Whether it is a combo box rather than a list view.</param>
    /// <returns>The element.</returns>
    private static ITextRows RowsFor(bool onComboBox) => onComboBox ? new ComboBox() : new ListView();

    /// <summary>Applies a case's steps to a bound collection and checks the rows after each.</summary>
    /// <param name="shape">The case.</param>
    /// <returns><see langword="true"/> when every check holds.</returns>
    private static bool RowsHold(ListCase shape)
    {
        using var view = RowsFor(shape.OnComboBox);
        using var sources = new Signal<IEnumerable<string>?>();
        using var selections = new Signal<string?>();
        var failures = new List<Exception>();
        using var rows = ItemLists.Bind(view, sources, static item => item, failures.Add);
        using var following = rows.FollowSelection(selections, failures.Add);
        ObservableCollection<string>? model = [];
        sources.OnNext(model);
        var made = 0;
        string? selected = null;
        foreach (var step in shape.Steps)
        {
            model = Apply(model, step, sources, ref made);
            if (selected is null && model is { Count: > 0 })
            {
                selected = model[shape.Pick % model.Count];
                selections.OnNext(selected);
            }

            var expected = selected is null || model is null ? -1 : model.IndexOf(selected);
            if (!view.Items.SequenceEqual(model ?? []) || rows.Count != view.Items.Count || view.SelectedIndex != expected)
            {
                return false;
            }
        }

        return failures.Count == 0;
    }

    /// <summary>Applies one change to the collection, or binds a new collection or none.</summary>
    /// <param name="model">The collection bound now, or <see langword="null"/>.</param>
    /// <param name="step">The change.</param>
    /// <param name="sources">The binding's source.</param>
    /// <param name="made">How many items were made, for unique names.</param>
    /// <returns>The collection bound after the change.</returns>
    private static ObservableCollection<string>? Apply(ObservableCollection<string>? model, CollectionStep step, Signal<IEnumerable<string>?> sources, ref int made)
    {
        if (step.Kind is CollectionChange.NewCollection or CollectionChange.NoCollection || model is null)
        {
            var fresh = step.Kind == CollectionChange.NoCollection ? null : new ObservableCollection<string>();
            sources.OnNext(fresh);
            return fresh;
        }

        var name = made.ToString(CultureInfo.InvariantCulture);
        made++;
        if (step.Kind == CollectionChange.Clear || model.Count == 0)
        {
            model.Clear();
            model.Add(name);
            return model;
        }

        Change(model, step, name);
        return model;
    }

    /// <summary>Changes a collection that holds items.</summary>
    /// <param name="model">The collection.</param>
    /// <param name="step">The change.</param>
    /// <param name="name">The name of an item the change adds.</param>
    private static void Change(ObservableCollection<string> model, CollectionStep step, string name)
    {
        var count = model.Count;
        var first = step.First % count;
        var second = step.Second % count;
        if (step.Kind == CollectionChange.Remove)
        {
            model.RemoveAt(first);
        }
        else if (step.Kind == CollectionChange.Move)
        {
            model.Move(first, second);
        }
        else if (step.Kind == CollectionChange.Replace)
        {
            model[first] = name;
        }
        else
        {
            model.Insert(step.Kind == CollectionChange.Add ? count : first, name);
        }
    }

    /// <summary>One case: the collection's changes, which item to select once there is one, and which element shows the rows.</summary>
    /// <param name="Steps">The changes.</param>
    /// <param name="Pick">Picks the selected item from the collection.</param>
    /// <param name="OnComboBox">Whether a combo box shows the rows rather than a list view.</param>
    private sealed record ListCase(CollectionStep[] Steps, int Pick, bool OnComboBox);
}
