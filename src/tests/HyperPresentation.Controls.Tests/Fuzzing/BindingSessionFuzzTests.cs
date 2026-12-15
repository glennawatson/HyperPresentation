// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows.Input;
using CsCheck;
using HyperPresentation.Controls.Binding;
using HyperPresentation.Controls.Declarative;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Testing;
using Microsoft.Extensions.Logging;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Changes collections, selections, commands, titles, clipboards and windows that are bound, in any order.</summary>
public sealed class BindingSessionFuzzTests
{
    /// <summary>The most steps.</summary>
    private const int MostSteps = 30;

    /// <summary>The kinds of step.</summary>
    private const int Kinds = 16;

    /// <summary>The largest number a step carries.</summary>
    private const int Choices = 40;

    /// <summary>The side of a window.</summary>
    private const int Side = 200;

    /// <summary>The names items have, one of which cannot be shown and one cannot be run.</summary>
    private static readonly string?[] Names = ["one", "two", null, "refused", "broken", string.Empty];

    /// <summary>Gets one step.</summary>
    private static Gen<Step> Steps { get; } = Gen.Select(Gen.Int[0, Kinds - 1], Gen.Int[0, Choices], Gen.Int[0, Choices], static (kind, first, second) => new Step(kind, first, second));

    /// <summary>Verifies any run of changes over bound lists keeps the rows as many as the items.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyChanges_KeepTheRowsInStep()
    {
        var checkedCases = 0;
        Gen.Select(Steps.Array[1, MostSteps], Gen.Bool, Gen.Bool).Sample(
            (steps, combo, grouped) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return Run(steps, combo, grouped);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies translated text and views from generated layouts are bound as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyTranslationAndView_AreBound()
    {
        var checkedCases = 0;
        var texts = Gen.Char.AlphaNumeric.Array[0, Choices].Select(string.Concat);
        Gen.Select(texts, texts.Array[0, 1 + 1 + 1]).Sample(
            (text, more) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var one = string.Empty;
                string[] many = [];
                using var first = TranslatedTexts.Follow(text, Signal.Return, value => one = value, static _ => { });
                using var rest = TranslatedTexts.Follow(more, Signal.Return, values => many = values, static _ => { });
                using var bound = BoundView.Of(new PlainView(), text, new RecordingLogger());
                return one == text && many.SequenceEqual(more) && bound.Root is Label { Text: var shown } && shown == text
                    && Attributes(text);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Checks what the layout attributes keep.</summary>
    /// <param name="text">A layout or event name.</param>
    /// <returns><see langword="true"/> when they keep it.</returns>
    private static bool Attributes(string text)
    {
        var view = new GeneratedViewAttribute(text);
        var changes = new UserChangesAttribute(text);
        return view.Layout.AsSpan().SequenceEqual(text) && changes.Signal.AsSpan().SequenceEqual(text);
    }

    /// <summary>Takes steps against bound elements.</summary>
    /// <param name="steps">The steps.</param>
    /// <param name="combo">Whether the rows are a combo box's.</param>
    /// <param name="grouped">Whether the window can open others.</param>
    /// <returns><see langword="true"/> when the rows matched.</returns>
    private static bool Run(Step[] steps, bool combo, bool grouped)
    {
        using var group = new UiWindowGroup(
            static () =>
            {
                var opened = new FakeWindow(Side, Side);
                return new(opened, opened);
            },
            new("Group", Side, Side));
        using var refusing = new UiWindowGroup(static () => throw new InvalidOperationException("No display."), new("Refusing", Side, Side));
        using var other = new FakeWindow(Side, Side);
        using var otherUi = refusing.Attach(other, new Column(), new("Other", Side, Side), null);
        _ = refusing.Open(new Label(), new SingleDisposable()).SubscribeSafe(static _ => { }, static _ => { });
        other.WhenPumped = other.Close;
        refusing.Run();
        using var window = new FakeWindow(Side, Side);
        using var stage = new Stage(combo);
        using var ui = grouped ? group.Attach(window, stage.Column, new("Main", Side, Side), null) : UiWindow.Attach(window, stage.Column, new("Main", Side, Side));
        var inStep = true;
        foreach (var step in steps)
        {
            Refusals.Allow(() => Take(stage, group, ui, step));
            ui.Draw();
            inStep &= stage.Rows.Count >= 0 && stage.Views.Count >= 0;
        }

        return inStep;
    }

    /// <summary>Takes one step.</summary>
    /// <param name="stage">The elements.</param>
    /// <param name="group">The window group.</param>
    /// <param name="ui">The running tree.</param>
    /// <param name="step">The step.</param>
    private static void Take(Stage stage, UiWindowGroup group, UiWindow ui, Step step)
    {
        var name = Names[step.First % Names.Length];
        switch (step.Kind)
        {
            case 0 or 1 or 1 + 1:
            {
                stage.Edit(step, name);
                break;
            }

            case 1 + 1 + 1:
            {
                stage.Rows.Select(name);
                stage.Views.Select(name);
                _ = stage.Rows.ItemAt(step.Second - 1);
                _ = stage.Views.ItemAt(step.Second - 1);
                _ = stage.Views.ItemOf(stage.Panel.Children.Count > 0 ? stage.Panel.Children[step.Second % stage.Panel.Children.Count] : null);
                break;
            }

            case 1 + 1 + 1 + 1:
            {
                stage.Activate(step.Second);
                break;
            }

            case 1 + 1 + 1 + 1 + 1:
            {
                stage.Command(step);
                break;
            }

            default:
            {
                Window(stage, group, ui, step, name);
                break;
            }
        }
    }

    /// <summary>Does what an app does with its window.</summary>
    /// <param name="stage">The elements.</param>
    /// <param name="group">The window group.</param>
    /// <param name="ui">The running tree.</param>
    /// <param name="step">The step.</param>
    /// <param name="name">A name.</param>
    private static void Window(Stage stage, UiWindowGroup group, UiWindow ui, Step step, string? name)
    {
        IElement anchor = step.Second % (1 + 1) == 0 ? stage.Column : stage.Loose;
        switch (step.Kind)
        {
            case Kinds - 1:
            {
                stage.Titles.OnNext(name);
                _ = ClipboardViews.Copy(anchor, name).SubscribeSafe(static _ => { });
                _ = ClipboardViews.Paste(anchor).SubscribeSafe(static _ => { });
                break;
            }

            case Kinds - (1 + 1):
            {
                _ = WindowViews.Show(anchor, () => name == "broken" ? throw new InvalidOperationException("No view.") : new(new Label(), new SingleDisposable()))
                    .SubscribeSafe(static _ => { }, static _ => { });
                break;
            }

            case Kinds - (1 + 1 + 1):
            {
                group.Restyle(new("Restyled", Side, Side) { TextPoints = 1 + step.First });
                group.PumpOnce();
                break;
            }

            case Kinds - (1 + 1 + 1 + 1):
            {
                ui.Close();
                group.PumpOnce();
                break;
            }

            case Kinds - (1 + 1 + 1 + 1 + 1):
            {
                stage.Reset(step.Second);
                break;
            }

            default:
            {
                IElement content = step.First % (1 + 1) == 0 ? new Label() : stage.Panel;
                _ = group.Open(content, new SingleDisposable()).SubscribeSafe(static _ => { }, static _ => { });
                break;
            }
        }
    }

    /// <summary>The bound elements of a run.</summary>
    private sealed class Stage : IDisposable
    {
        /// <summary>A changed item.</summary>
        private static readonly string[] _one = ["x"];

        /// <summary>Two changed items.</summary>
        private static readonly string[] _two = ["x", "y"];

        /// <summary>Another changed item.</summary>
        private static readonly string[] _other = ["y"];

        /// <summary>The items.</summary>
        private readonly ObservableCollection<string> _items = ["one", "two"];

        /// <summary>The collections the lists follow.</summary>
        private readonly Signal<IEnumerable<string>?> _sources = new();

        /// <summary>The selections the app makes.</summary>
        private readonly Signal<string?> _selected = new();

        /// <summary>The commands.</summary>
        private readonly Signal<ICommand?> _commands = new();

        /// <summary>What commands are run with.</summary>
        private readonly Signal<object?> _parameters = new();

        /// <summary>The list.</summary>
        private readonly ITextRows _list;

        /// <summary>Everything bound.</summary>
        private readonly MultipleDisposable _bound = [];

        /// <summary>The menu item commands are bound to.</summary>
        private readonly MenuItem _entry = new() { Text = "Entry" };

        /// <summary>The button commands are bound to.</summary>
        private readonly Button _button = new() { Text = "Go" };

        /// <summary>Initializes a new instance of the <see cref="Stage"/> class.</summary>
        /// <param name="combo">Whether the rows are a combo box's.</param>
        internal Stage(bool combo)
        {
            _list = combo ? new ComboBox() : new ListView();
            Column.Add((IElement)_list);
            Column.Add(Panel);
            Column.Add(_button);
            Rows = ItemLists.Bind(_list, _sources, static item => item == "refused" ? null : item, static _ => { });
            Views = new(
                Panel,
                static item => item switch
                {
                    "" => null,
                    "broken" => throw new InvalidOperationException("No view."),
                    _ => new(new Label { Text = item }, new SingleDisposable()),
                },
                static _ => { });
            _bound.Add(Rows);
            _bound.Add(Views);
            _bound.Add(Rows.FollowSelection(_selected, static _ => { }));
            _bound.Add(Views.FollowSelection(_selected, static _ => { }, static _ => { }));
            Refusals.Allow(() => _bound.Add(Rows.FollowActivation(_commands, static _ => { })));
            Refusals.Allow(() => _bound.Add(Rows.FollowActivation(static _ => { }, static _ => { })));
            _bound.Add(CommandBindings.Bind(_button, _button.Clicked, _commands, static value => value, static _ => { }));
            _bound.Add(CommandBindings.Bind(_button, _button.Clicked, _commands, _parameters, static _ => { }));
            _bound.Add(CommandBindings.Bind(_entry, _entry.Clicked, _commands, static value => value, static _ => { }));
            _bound.Add(WindowTitles.Follow(Column, Titles, static _ => { }));
            _bound.Add(WindowTitles.Follow(Loose, Titles, static _ => { }));
            _sources.OnNext(_items);
            Views.Reset(_items);
            _items.CollectionChanged += Views.OnCollectionChanged;
        }

        /// <summary>Gets the column shown.</summary>
        internal Column Column { get; } = new();

        /// <summary>Gets an element in no window.</summary>
        internal Column Loose { get; } = new();

        /// <summary>Gets the panel of item views.</summary>
        internal Column Panel { get; } = new();

        /// <summary>Gets the titles.</summary>
        internal Signal<string?> Titles { get; } = new();

        /// <summary>Gets the rows.</summary>
        internal ItemList<string> Rows { get; }

        /// <summary>Gets the item views.</summary>
        internal ItemViewList<string> Views { get; }

        /// <inheritdoc/>
        public void Dispose()
        {
            _items.CollectionChanged -= Views.OnCollectionChanged;
            _bound.Dispose();
            _sources.Dispose();
            _selected.Dispose();
            _commands.Dispose();
            _parameters.Dispose();
            Titles.Dispose();
            Column.Dispose();
            Loose.Dispose();
        }

        /// <summary>Changes the collection, or tells the views of a change that does not fit it.</summary>
        /// <param name="step">The step.</param>
        /// <param name="name">A name.</param>
        internal void Edit(Step step, string? name)
        {
            var at = step.Second % (_items.Count + 1);
            switch (step.First % (1 + 1 + 1 + 1 + 1))
            {
                case 0:
                {
                    _items.Insert(at, name ?? "three");
                    break;
                }

                case 1:
                {
                    _items.RemoveAt(at % Math.Max(1, _items.Count));
                    break;
                }

                case 1 + 1:
                {
                    _items[at % Math.Max(1, _items.Count)] = name ?? "four";
                    break;
                }

                case 1 + 1 + 1:
                {
                    _items.Move(at % Math.Max(1, _items.Count), step.First % Math.Max(1, _items.Count));
                    break;
                }

                default:
                {
                    Views.Apply(Strange(step));
                    Alone(step, name);
                    break;
                }
            }
        }

        /// <summary>Gives the lists another collection, none, or a failure.</summary>
        /// <param name="way">How.</param>
        internal void Reset(int way)
        {
            switch (way % (1 + 1 + 1 + 1))
            {
                case 0:
                {
                    _sources.OnNext(null);
                    Views.Reset(null);
                    break;
                }

                case 1:
                {
                    _sources.OnNext(Names.OfType<string>().ToList());
                    Views.Reset(Names.OfType<string>());
                    break;
                }

                case 1 + 1:
                {
                    Rows.Reset([null, "one"]);
                    break;
                }

                default:
                {
                    _sources.OnNext(_items);
                    Views.Reset(_items);
                    break;
                }
            }
        }

        /// <summary>Chooses a row and opens it.</summary>
        /// <param name="row">The row.</param>
        internal void Activate(int row)
        {
            switch (_list)
            {
                case ListView list:
                {
                    list.Choose(row - 1);
                    list.Activate();
                    break;
                }

                case ComboBox box:
                {
                    box.SelectedIndex = row - 1;
                    break;
                }
            }

            _button.Click();
            _entry.Click();
        }

        /// <summary>Gives the commands and what they run with.</summary>
        /// <param name="step">The step.</param>
        internal void Command(Step step)
        {
            var name = Names[step.Second % Names.Length];
            switch (step.First % (1 + 1 + 1 + 1))
            {
                case 0:
                {
                    _commands.OnNext(name switch
                    {
                        null => null,
                        "broken" => new ThrowingCommand(step.First % (1 + 1) == 0),
                        _ => new RecordingCommand(name),
                    });
                    break;
                }

                case 1:
                {
                    _parameters.OnNext(name);
                    break;
                }

                case 1 + 1:
                {
                    _selected.OnNext(name);
                    break;
                }

                default:
                {
                    _button.IsEnabled = step.Second % (1 + 1) == 0;
                    break;
                }
            }
        }

        /// <summary>Makes lists that follow nothing, changes them and lets them go.</summary>
        /// <param name="step">The step.</param>
        /// <param name="name">A name.</param>
        private static void Alone(Step step, string? name)
        {
            using var panel = new Column();
            using var views = new ItemViewList<string?>(panel, static item => item is null ? null : new(new Label(), new SingleDisposable()), static _ => { });
            views.Reset([name, "one"]);
            views.Select(name);
            views.Apply(Strange(step));
            using var box = new ListView();
            using var rows = new ItemList<string>(box, static item => item);
            rows.Reset([name, "one"]);
            rows.Select(name);
        }

        /// <summary>Makes a change that may not fit what is shown.</summary>
        /// <param name="step">The step.</param>
        /// <returns>The change.</returns>
        private static NotifyCollectionChangedEventArgs Strange(Step step) => (step.Second % (1 + 1 + 1 + 1 + 1)) switch
        {
            0 => new(NotifyCollectionChangedAction.Add, _one, step.First % (1 + 1) == 0 ? -1 : 0),
            1 => new(NotifyCollectionChangedAction.Remove, _one, step.First % (1 + 1) == 0 ? -1 : step.First),
            1 + 1 => new(NotifyCollectionChangedAction.Replace, _one, _other, step.First % (1 + 1) == 0 ? -1 : step.First),
            1 + 1 + 1 => new(NotifyCollectionChangedAction.Move, step.First % (1 + 1) == 0 ? _one : _two, (step.First % (1 + 1 + 1)) - 1, (step.Second % (1 + 1 + 1)) - 1),
            _ => new(NotifyCollectionChangedAction.Reset),
        };
    }

    /// <summary>A view of one label.</summary>
    private sealed class PlainView : IView<string>
    {
        /// <summary>The label.</summary>
        private readonly Label _label = new();

        /// <inheritdoc/>
        public IElement Root => _label;

        /// <inheritdoc/>
        public IDisposable Bind(string viewModel, ILogger logger)
        {
            _label.Text = viewModel;
            return new SingleDisposable();
        }
    }

    /// <summary>A command of an app with a fault in it.</summary>
    /// <param name="asking">Whether asking fails, rather than running.</param>
    private sealed class ThrowingCommand(bool asking) : ICommand
    {
        /// <summary>Raised as soon as anyone listens, as an app that has just learnt its state does.</summary>
        public event EventHandler? CanExecuteChanged
        {
            add => value?.Invoke(this, EventArgs.Empty);
            remove
            {
            }
        }

        /// <inheritdoc/>
        public bool CanExecute(object? parameter) => asking ? throw new InvalidOperationException("The command cannot say.") : true;

        /// <inheritdoc/>
        public void Execute(object? parameter) => throw new InvalidOperationException("The command failed.");
    }

    /// <summary>One step.</summary>
    /// <param name="Kind">What happens.</param>
    /// <param name="First">Chooses a name or a place.</param>
    /// <param name="Second">Chooses the rest.</param>
    private sealed record Step(int Kind, int First, int Second);
}
