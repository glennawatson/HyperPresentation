// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.Globalization;
using CsCheck;
using HyperPresentation.Controls.Binding;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Controls.Tests.Layouts;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>
/// Checks the binding runtime the layout generator writes calls to against plain models: item views against a list, property
/// observation against the reports raised, paths against the latest owner, commands against whether they can run, content views,
/// dialogs and the window's posted work.
/// </summary>
public sealed class BindingFuzzTests
{
    /// <summary>The most steps in a case.</summary>
    private const int MostSteps = 24;

    /// <summary>The number of commands a command case picks from.</summary>
    private const int Commands = 3;

    /// <summary>The name of the property the observation follows.</summary>
    private const string Followed = "Value";

    /// <summary>Gets the collection steps.</summary>
    private static Gen<CollectionStep[]> CollectionSteps { get; } =
        Gen.Select(Gen.Enum<CollectionChange>(), Gen.Int[0, MostSteps], Gen.Int[0, MostSteps], static (kind, first, second) => new CollectionStep(kind, first, second)).Array[0, MostSteps];

    /// <summary>Gets the command steps.</summary>
    private static Gen<CommandStep[]> CommandSteps { get; } =
        Gen.Select(Gen.Enum<CommandAction>(), Gen.Int[0, Commands - 1], static (kind, pick) => new CommandStep(kind, pick)).Array[0, MostSteps];

    /// <summary>Gets the names a change report carries: the followed one, another, empty or none.</summary>
    private static Gen<string?> Reported { get; } = Gen.OneOf(Followed, "Other", string.Empty, (string?)null);

    /// <summary>Verifies that item views always match the bound collection's items, in its order, through any changes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ItemViews_MatchTheCollection()
    {
        var cases = 0;
        CollectionSteps.Sample(
            steps =>
            {
                _ = Interlocked.Increment(ref cases);
                return ItemViewsHold(steps);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a property observation reports the value once on subscribing and once per covering report, and none after disposal.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task PropertyObservation_ReportsCoveredChanges()
    {
        var cases = 0;
        Reported.Array[0, MostSteps].Sample(
            names =>
            {
                _ = Interlocked.Increment(ref cases);
                return ObservationHolds(names);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a path gives the latest owner's value, the fallback without one, and writes changes only to the latest owner.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Paths_FollowTheLatestOwner()
    {
        var cases = 0;
        Gen.Int[-1, Commands - 1].Array[1, MostSteps].Sample(
            picks =>
            {
                _ = Interlocked.Increment(ref cases);
                return PathHolds(picks);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a command link enables its element exactly while its command can run, and runs it only then.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task CommandLink_EnablesAndRunsOnlyWhenItCan()
    {
        var cases = 0;
        CommandSteps.Sample(
            steps =>
            {
                _ = Interlocked.Increment(ref cases);
                return CommandHolds(steps);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a content view always shows the latest view model, and nothing without one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ContentViews_ShowTheLatest()
    {
        var cases = 0;
        Gen.Int[-1, Commands - 1].Array[0, MostSteps].Sample(
            picks =>
            {
                _ = Interlocked.Increment(ref cases);
                return ContentHolds(picks);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a shown dialog reports exactly how it closed, and leaves the host with no dialog once answered or dropped.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Dialogs_ReportHowTheyClosed()
    {
        var cases = 0;
        Gen.Enum<DialogEnd>().Array[0, MostSteps].Sample(
            closes =>
            {
                _ = Interlocked.Increment(ref cases);
                return DialogsHold(closes);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(cases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that posted work runs once, in order, on the next drain, and never work posted during a drain.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task WindowContext_RunsPostedWorkInOrder()
    {
        var cases = 0;
        Gen.Int[0, MostSteps].Array[0, MostSteps].Sample(
            posts =>
            {
                _ = Interlocked.Increment(ref cases);
                return ContextHolds(posts);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Runs one collection case.</summary>
    /// <param name="steps">The changes.</param>
    /// <returns>Whether the views matched the collection after every change.</returns>
    private static bool ItemViewsHold(CollectionStep[] steps)
    {
        using var panel = new Column();
        using var sources = new Signal<IEnumerable<string>?>();
        var failures = new List<Exception>();
        using var views = ItemViews.Bind(panel, sources, static item => new BoundView(new Label { Text = item }, new MultipleDisposable()), failures.Add);
        ObservableCollection<string>? model = [];
        sources.OnNext(model);
        var made = 0;
        foreach (var step in steps)
        {
            model = Apply(model, step, sources, ref made);
            if (!Matches(panel, views, model))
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

        var count = model.Count;
        var name = made.ToString(CultureInfo.InvariantCulture);
        made++;
        switch (step.Kind)
        {
            case CollectionChange.Add:
            {
                model.Add(name);
                break;
            }

            case CollectionChange.Insert:
            {
                model.Insert(step.First % (count + 1), name);
                break;
            }

            case CollectionChange.Remove when count > 0:
            {
                model.RemoveAt(step.First % count);
                break;
            }

            case CollectionChange.Move when count > 0:
            {
                model.Move(step.First % count, step.Second % count);
                break;
            }

            case CollectionChange.Replace when count > 0:
            {
                model[step.First % count] = name;
                break;
            }

            default:
            {
                model.Clear();
                break;
            }
        }

        return model;
    }

    /// <summary>Gets whether a panel's labels and the list's items match the collection.</summary>
    /// <param name="panel">The panel.</param>
    /// <param name="views">The item views.</param>
    /// <param name="model">The collection, or <see langword="null"/> for none.</param>
    /// <returns><see langword="true"/> when they match.</returns>
    private static bool Matches(Column panel, ItemViewList<string> views, ObservableCollection<string>? model)
    {
        var expected = model ?? [];
        if (panel.Children.Count != expected.Count || views.Count != expected.Count)
        {
            return false;
        }

        for (var i = 0; i < expected.Count; i++)
        {
            if (((Label)panel.Children[i]).Text != expected[i] || views.ItemAt(i) != expected[i] || views.ItemOf(panel.Children[i]) != expected[i] || views.IndexOf(expected[i]) != i)
            {
                return false;
            }
        }

        return views.ItemAt(expected.Count) is null && views.IndexOf(null) == -1;
    }

    /// <summary>Runs one observation case.</summary>
    /// <param name="names">The names reported.</param>
    /// <returns>Whether the values matched the reports.</returns>
    private static bool ObservationHolds(string?[] names)
    {
        var model = new ReportingModel();
        var values = new List<int>();
        var expected = new List<int> { 0 };
        using (PropertyChanges.Observe(model, Followed, static source => source.Value).SubscribeSafe(values.Add))
        {
            foreach (var name in names)
            {
                model.Value++;
                model.Report(name);
                if (PropertyChanges.Covers(name, Followed))
                {
                    expected.Add(model.Value);
                }
            }
        }

        model.Report(Followed);
        return values.SequenceEqual(expected) && !model.IsFollowed;
    }

    /// <summary>Runs one path case: owners are picked from a few books, or none.</summary>
    /// <param name="picks">The owner picked at each step, -1 for none.</param>
    /// <returns>Whether the path matched the latest owner.</returns>
    private static bool PathHolds(int[] picks)
    {
        var books = new BookViewModel[Commands];
        for (var i = 0; i < books.Length; i++)
        {
            books[i] = new(i.ToString(CultureInfo.InvariantCulture));
        }

        using var owners = new Signal<BookViewModel?>();
        using var edits = new Signal<string>();
        var titles = BindingPaths.Then(owners, static book => PropertyChanges.Observe(book!, nameof(BookViewModel.Title), static b => b.Title), "none");
        var last = string.Empty;
        using var shown = titles.SubscribeSafe(title => last = title);
        using var written = BindingPaths.WriteBack(owners, edits, static (book, title) => book!.Title = title, static _ => { });
        foreach (var pick in picks)
        {
            var owner = pick < 0 ? null : books[pick];
            owners.OnNext(owner);
            edits.OnNext("edited");
            if (last != (owner is null ? "none" : "edited"))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Runs one command case.</summary>
    /// <param name="steps">The actions.</param>
    /// <returns>Whether the element and runs matched the commands.</returns>
    private static bool CommandHolds(CommandStep[] steps)
    {
        using var button = new Button();
        var commands = new TestCommand<int>[Commands];
        for (var i = 0; i < commands.Length; i++)
        {
            commands[i] = new();
        }

        var failures = new List<Exception>();
        var link = new CommandLink(button, failures.Add);
        TestCommand<int>? current = null;
        var expectedRuns = 0;
        foreach (var step in steps)
        {
            current = Act(link, commands, current, step, ref expectedRuns);
            if (button.IsEnabled != (current?.CanRun ?? false))
            {
                return false;
            }
        }

        link.Dispose();
        return commands.Sum(static command => command.Runs.Count) == expectedRuns && Array.TrueForAll(commands, static command => !command.IsFollowed)
            && failures.Count == commands.Sum(static command => command.Failed);
    }

    /// <summary>Does one action to a command link.</summary>
    /// <param name="link">The link.</param>
    /// <param name="commands">The commands.</param>
    /// <param name="current">The command followed now.</param>
    /// <param name="step">The action.</param>
    /// <param name="expectedRuns">The runs expected so far.</param>
    /// <returns>The command followed after it.</returns>
    private static TestCommand<int>? Act(CommandLink link, TestCommand<int>[] commands, TestCommand<int>? current, CommandStep step, ref int expectedRuns)
    {
        switch (step.Kind)
        {
            case CommandAction.Follow:
            {
                link.Follow(commands[step.Pick]);
                return commands[step.Pick];
            }

            case CommandAction.FollowNone:
            {
                link.Follow(null);
                return null;
            }

            case CommandAction.Choose:
            {
                link.Choose(step.Pick);
                return current;
            }

            case CommandAction.Run:
            {
                expectedRuns += current is { CanRun: true, Fails: false } ? 1 : 0;
                link.Run(step.Pick);
                return current;
            }

            case CommandAction.Break:
            {
                commands[step.Pick].Fails = !commands[step.Pick].Fails;
                return current;
            }

            default:
            {
                commands[step.Pick].CanRun = !commands[step.Pick].CanRun;
                return current;
            }
        }
    }

    /// <summary>Runs one content case.</summary>
    /// <param name="picks">The view model shown at each step, -1 for none.</param>
    /// <returns>Whether the panel always showed the latest.</returns>
    private static bool ContentHolds(int[] picks)
    {
        using var panel = new Column();
        using var models = new Signal<string?>();
        var failures = new List<Exception>();
        using var slot = ContentViews.Bind(panel, models, static model => new BoundView(new Label { Text = model! }, new MultipleDisposable()), failures.Add);
        foreach (var pick in picks)
        {
            var model = pick < 0 ? null : pick.ToString(CultureInfo.InvariantCulture);
            models.OnNext(model);
            var shows = model is null ? panel.Children.Count == 0 : panel.Children.Count == 1 && ((Label)panel.Children[0]).Text == model && slot.Current == model;
            if (!shows)
            {
                return false;
            }
        }

        return failures.Count == 0;
    }

    /// <summary>Runs one dialog case: each dialog is accepted, closed, or dropped by its subscriber.</summary>
    /// <param name="closes">How each dialog ends.</param>
    /// <returns>Whether every answer matched and no dialog was left shown.</returns>
    private static bool DialogsHold(DialogEnd[] closes)
    {
        using var window = new Column();
        using var driver = new ElementDriver(window);
        foreach (var close in closes)
        {
            var answers = new List<bool>();
            var dialog = new Dialog { Title = "Asked" };
            using var shown = DialogViews.Show(window, () => new BoundView(dialog, new MultipleDisposable())).SubscribeSafe(answers.Add);
            if (!ReferenceEquals(driver.Host.Dialog, dialog))
            {
                return false;
            }

            if (close == DialogEnd.AnswerNothing)
            {
                dialog.DialogResult = null;
                if (!ReferenceEquals(driver.Host.Dialog, dialog))
                {
                    return false;
                }
            }

            End(dialog, shown, close);
            var expected = close switch
            {
                DialogEnd.Accept or DialogEnd.AnswerYes => answers.SequenceEqual([true]),
                DialogEnd.Close or DialogEnd.AnswerNo => answers.SequenceEqual([false]),
                _ => answers.Count == 0,
            };
            if (!expected || driver.Host.Dialog is not null)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Ends a shown dialog one of three ways.</summary>
    /// <param name="dialog">The dialog.</param>
    /// <param name="shown">The subscription that showed it.</param>
    /// <param name="close">How it ends.</param>
    private static void End(Dialog dialog, IDisposable shown, DialogEnd close)
    {
        switch (close)
        {
            case DialogEnd.Accept:
            {
                dialog.Accept();
                break;
            }

            case DialogEnd.Close:
            {
                dialog.Close();
                break;
            }

            case DialogEnd.AnswerYes:
            {
                dialog.DialogResult = true;
                break;
            }

            case DialogEnd.AnswerNo:
            {
                dialog.DialogResult = false;
                break;
            }

            default:
            {
                shown.Dispose();
                break;
            }
        }
    }

    /// <summary>Runs one posted work case.</summary>
    /// <param name="posts">How many callbacks each post makes, each posting one more while it runs.</param>
    /// <returns>Whether the work ran in order, once, and left the work it posted for the next drain.</returns>
    private static bool ContextHolds(int[] posts)
    {
        using var window = new FakeWindow(1, 1);
        var context = new WindowSynchronizationContext(window);
        var ran = new List<int>();
        var next = 0;
        foreach (var count in posts)
        {
            for (var i = 0; i < count; i++)
            {
                context.Post(
                    state =>
                    {
                        ran.Add((int)state!);
                        context.Post(static _ => { }, null);
                    },
                    next);
                next++;
            }
        }

        var drained = context.Drain();
        var left = context.Waiting;
        context.Send(state => ran.Add((int)state!), -1);
        return drained == next && left == next && ran.Count == next + 1 && ran.Take(next).SequenceEqual(Enumerable.Range(0, next)) && ReferenceEquals(context.CreateCopy(), context);
    }
}
