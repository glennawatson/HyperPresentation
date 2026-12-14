// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Binding;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Testing;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Opens, stacks and closes dialogs, popups and menus while a screen reader comes, asks and goes, and canvases change their trees.</summary>
public sealed class LayerFuzzTests
{
    /// <summary>The most steps.</summary>
    private const int MostSteps = 40;

    /// <summary>The kinds of step.</summary>
    private const int Kinds = 18;

    /// <summary>The largest number a step carries.</summary>
    private const int Choices = 200;

    /// <summary>The side of the window.</summary>
    private const int Side = 500;

    /// <summary>Gets one step.</summary>
    private static Gen<Step> Steps { get; } = Gen.Select(Gen.Int[0, Kinds - 1], Gen.Int[0, Choices], Gen.Int[0, Choices], static (kind, first, second) => new Step(kind, first, second));

    /// <summary>Verifies any run of layers opening and closing under a screen reader leaves a host with nothing open once all are closed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyLayers_CloseToNothing()
    {
        var checkedCases = 0;
        Gen.Select(Steps.Array[1, MostSteps], Gen.Int[0, Choices]).Sample(
            (steps, setup) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return Run(steps, setup);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies a registry of canvas trees used on its own takes any order of mounting, asking and disposal.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyMounting_IsAnswered()
    {
        var checkedCases = 0;
        Gen.Select(Steps.Array[1, MostSteps], Gen.Int[0, Choices].Array[0, 1 + 1 + 1]).Sample(
            (steps, parts) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return Mount(steps, parts);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Mounts canvas trees on a registry of its own.</summary>
    /// <param name="steps">The steps.</param>
    /// <param name="parts">The shape of the trees.</param>
    /// <returns><see langword="true"/> when nothing stayed mounted after disposal.</returns>
    private static bool Mount(Step[] steps, int[] parts)
    {
        using var column = new Column();
        using var window = new FakeWindow(Side, Side);
        using var ui = UiWindow.Attach(window, column, new("Mounts", Side, Side));
        using var reader = ElementAccessibility.Attach(ui.Host);
        var registry = new CanvasAccessibility();
        Canvas[] canvases = [new(), new()];
        FuzzCanvasTree[] trees = [new(parts), new([0])];
        foreach (var canvas in canvases)
        {
            column.Add(canvas);
        }

        ui.Draw();
        foreach (var step in steps)
        {
            var canvas = canvases[step.First % canvases.Length];
            var tree = trees[step.Second % trees.Length];
            tree.Meddle = step.First % Kinds == 0 ? () => Swap(canvas, trees, tree, step) : null;
            Refusals.Allow(() => Ask(registry, reader, canvas, tree, step));
        }

        registry.Dispose();
        registry.Dispose();
        Refusals.Allow(() => Ask(registry, reader, canvases[0], trees[0], new(0, 0, 1)));
        return registry.RootOf(canvases[0]) < 0 && registry.RootOf(canvases[1]) < 0;
    }

    /// <summary>Changes a canvas's tree from inside a question to one, then stops doing so.</summary>
    /// <param name="canvas">The canvas.</param>
    /// <param name="trees">The trees.</param>
    /// <param name="asked">The tree being asked.</param>
    /// <param name="step">The step.</param>
    private static void Swap(Canvas canvas, FuzzCanvasTree[] trees, FuzzCanvasTree asked, Step step)
    {
        asked.Meddle = null;
        canvas.AccessibleContent = step.Second % (1 + 1 + 1) == 0 ? null : trees[(step.Second + step.First) % trees.Length];
    }

    /// <summary>Does one thing to the registry.</summary>
    /// <param name="registry">The registry.</param>
    /// <param name="reader">The reader told of changes.</param>
    /// <param name="canvas">The canvas.</param>
    /// <param name="tree">The tree.</param>
    /// <param name="step">The step.</param>
    private static void Ask(CanvasAccessibility registry, ElementAccessibility reader, Canvas canvas, FuzzCanvasTree tree, Step step)
    {
        switch (step.Kind % (Kinds >> 1))
        {
            case 0 or 1:
            {
                canvas.AccessibleContent = step.First % (1 + 1) == 0 ? tree : null;
                registry.Set(canvas, step.Second % Kinds == 0 ? null : tree, step.First % (1 + 1 + 1) != 0, reader);
                break;
            }

            case 1 + 1:
            {
                registry.UpdateViewport(canvas);
                registry.UpdateViewports();
                break;
            }

            case 1 + 1 + 1:
            {
                _ = registry.RootOf(canvas);
                _ = registry.FocusOf(canvas);
                break;
            }

            case 1 + 1 + 1 + 1:
            {
                _ = registry.Hit(canvas, step.First - (Choices >> 1) + (int)canvas.Bounds.X, step.Second - (Choices >> 1) + (int)canvas.Bounds.Y);
                break;
            }

            case 1 + 1 + 1 + 1 + 1:
            {
                _ = registry.TryAddress(registry.RootOf(canvas), out _);
                _ = registry.TryAddress(step.Second, out _);
                break;
            }

            default:
            {
                tree.Raise((AccessibleChangeKind)(step.First % Kinds), (step.Second % Kinds) - 1);
                break;
            }
        }
    }

    /// <summary>Takes steps against a host with layers.</summary>
    /// <param name="steps">The steps.</param>
    /// <param name="setup">Chooses the settings.</param>
    /// <returns><see langword="true"/> when nothing stayed open.</returns>
    private static bool Run(Step[] steps, int setup)
    {
        using var window = new FakeWindow(Side, Side);
        using var stage = new Stage(setup);
        using var title = new Signal<string?>();
        using var following = WindowTitles.Follow(stage.Column, title, static _ => { });
        title.OnNext(setup % (1 + 1) == 0 ? "Waiting" : null);
        using var ui = UiWindow.Attach(window, stage.Column, new("Layers", Side, Side));
        ui.Draw();
        stage.Open(ui.Host, setup);
        foreach (var step in steps)
        {
            Refusals.Allow(() => stage.Take(ui, step));
            Refusals.Allow(ui.Draw);
        }

        stage.Reader?.Dispose();
        stage.Reader?.Dispose();
        ui.Host.CloseMenus();
        ui.Host.CloseAllPopups();
        for (var i = 0; i < steps.Length && ui.Host.Dialog is not null; i++)
        {
            ui.Host.CloseDialog();
        }

        return ui.Host.Popup is null && !ui.Host.IsMenuOpen;
    }

    /// <summary>The layers of a run.</summary>
    private sealed class Stage : IDisposable
    {
        /// <summary>The dialogs.</summary>
        private readonly Dialog[] _dialogs = [new() { Title = "One" }, new() { Title = "Two" }, new() { Title = "Three" }];

        /// <summary>The popover.</summary>
        private readonly Popover _popover = new();

        /// <summary>The panel inside the popover, which opens over it.</summary>
        private readonly Column _inner = new();

        /// <summary>A popup on its own.</summary>
        private readonly Column _popup = new();

        /// <summary>The menu.</summary>
        private readonly Menu _menu = new();

        /// <summary>A menu that is in the tree already.</summary>
        private readonly Menu _placed = new();

        /// <summary>A dialog that is in the tree already.</summary>
        private readonly Dialog _fixed = new() { Title = "Fixed" };

        /// <summary>The canvas.</summary>
        private readonly Canvas _canvas = new() { IsFocusable = true };

        /// <summary>The canvas's trees.</summary>
        private readonly FuzzCanvasTree[] _trees;

        /// <summary>Initializes a new instance of the <see cref="Stage"/> class.</summary>
        /// <param name="setup">Chooses the settings.</param>
        internal Stage(int setup)
        {
            _trees = [new([0, setup]), new([setup, 0, 1])];
            foreach (var dialog in _dialogs)
            {
                dialog.Add(new Button { Text = "OK" });
                dialog.Add(new Canvas { AccessibleContent = _trees[1], IsFocusable = true });
            }

            _inner.Add(new TextField());
            _popover.Add(_inner);
            _popup.Add(new Button { Text = "In popup" });
            var deeper = new MenuItem { Text = "_Open" };
            deeper.Add(new MenuItem { Text = "_Recent" });
            _menu.Add(deeper);
            var page = new TabPage { Header = "Page" };
            page.Add(new Button { Text = "On the page" });
            var tabs = new TabView();
            tabs.Add(page);
            Column.Add(new Button { Text = "Go" });
            Column.Add(tabs);
            Column.Add(_canvas);
            Column.Add(new ComboBox { Items = ["a", "b"] });
            Column.Add(_placed);
            Column.Add(_fixed);
        }

        /// <summary>Gets the column shown.</summary>
        internal Column Column { get; } = new();

        /// <summary>Gets the reader, once one has come.</summary>
        internal ElementAccessibility? Reader { get; private set; }

        /// <inheritdoc/>
        public void Dispose()
        {
            foreach (var dialog in _dialogs)
            {
                dialog.Dispose();
            }

            _popover.Dispose();
            _popup.Dispose();
            _menu.Dispose();
            Column.Dispose();
        }

        /// <summary>Opens layers before the reader comes.</summary>
        /// <param name="host">The host.</param>
        /// <param name="setup">Chooses what is open.</param>
        internal void Open(ElementHost host, int setup)
        {
            if ((setup & (1 + 1)) != 0)
            {
                host.ShowDialog(_dialogs[0]);
            }

            if ((setup & (1 + 1 + 1 + 1)) != 0)
            {
                host.OpenPopup(_popup);
            }

            if ((setup & 1) != 0)
            {
                Reader = ElementAccessibility.Attach(host);
            }
        }

        /// <summary>Takes one step.</summary>
        /// <param name="ui">The running tree.</param>
        /// <param name="step">The step.</param>
        internal void Take(UiWindow ui, Step step)
        {
            var host = ui.Host;
            var dialog = _dialogs[step.First % _dialogs.Length];
            switch (step.Kind)
            {
                case 0:
                {
                    host.ShowDialog(step.Second % Kinds == 0 ? _fixed : dialog);
                    break;
                }

                case 1:
                {
                    host.PushDialog(dialog);
                    break;
                }

                case 1 + 1:
                {
                    _ = step.Second % (1 + 1) == 0 && host.CloseDialog(dialog);
                    host.CloseDialog();
                    break;
                }

                case 1 + 1 + 1:
                {
                    host.ShowPopover(_popover, Column.Children[step.First % Column.Children.Count]);
                    break;
                }

                case 1 + 1 + 1 + 1:
                {
                    host.OpenPopup(step.Second % (1 + 1) == 0 ? _inner : _popup, step.First % (1 + 1) == 0);
                    break;
                }

                case 1 + 1 + 1 + 1 + 1:
                {
                    host.ClosePopup();
                    break;
                }

                case 1 + 1 + 1 + 1 + 1 + 1:
                {
                    host.ShowMenu(step.Second % Kinds == 0 ? _placed : _menu, step.First, step.Second);
                    break;
                }

                default:
                {
                    Change(host, step);
                    break;
                }
            }
        }

        /// <summary>Gets the parts of a published tree.</summary>
        /// <param name="reader">The tree.</param>
        /// <returns>Their identifiers.</returns>
        private static List<AccessibleNode> Parts(ElementAccessibility reader)
        {
            var parts = new List<AccessibleNode>();
            var waiting = new Stack<int>();
            waiting.Push(reader.RootId);
            while (waiting.TryPop(out var id))
            {
                if (reader.Get(id) is not { } node)
                {
                    continue;
                }

                parts.Add(node);
                foreach (var child in node.Children)
                {
                    waiting.Push(child);
                }
            }

            return parts;
        }

        /// <summary>Has the reader come, ask or go.</summary>
        /// <param name="host">The host.</param>
        /// <param name="step">The step.</param>
        private void Ask(ElementHost host, Step step)
        {
            if (Reader is null)
            {
                Reader = ElementAccessibility.Attach(host);
                return;
            }

            if (step.Second % Kinds == 0)
            {
                Reader.Dispose();
                Reader = null;
                return;
            }

            if (Parts(Reader) is not { Count: > 0 } parts)
            {
                return;
            }

            var node = parts[step.First % parts.Count];
            _ = Reader.HitTest(node.Bounds.X + (node.Bounds.Width >> 1), node.Bounds.Y + (node.Bounds.Height >> 1));
            _ = Reader.DoAction(node.Id, step.Second % (1 + 1));
            _ = Reader.Focus(node.Id);
            _ = Reader.SetCaret(node.Id, step.First % Kinds);
            _ = Reader.Get(step.Second);
            Reader.Sync();
        }

        /// <summary>Changes what is in the tree.</summary>
        /// <param name="host">The host.</param>
        /// <param name="step">The step.</param>
        private void Change(ElementHost host, Step step)
        {
            var tree = _trees[step.First % _trees.Length];
            switch (step.Kind)
            {
                case Kinds - 1:
                {
                    _canvas.AccessibleContent = step.Second % (1 + 1 + 1) == 0 ? null : tree;
                    tree.Raise((AccessibleChangeKind)(step.First % Kinds), (step.Second % Kinds) - 1);
                    break;
                }

                case Kinds - (1 + 1):
                {
                    tree.Meddle = () =>
                    {
                        tree.Meddle = null;
                        _canvas.AccessibleContent = step.Second % (1 + 1) == 0 ? null : _trees[step.Second % _trees.Length];
                    };
                    _canvas.AccessibleContent = tree;
                    break;
                }

                case Kinds - (1 + 1 + 1):
                {
                    var taken = Column.Children[step.First % Column.Children.Count];
                    host.ForgetBranch(step.Second % (1 + 1) == 0 ? taken : _popover);
                    break;
                }

                case Kinds - (1 + 1 + 1 + 1):
                {
                    _ = Column.Remove(_canvas);
                    Column.Add(_canvas);
                    host.ShowToast("Done", InfoKind.Success);
                    break;
                }

                case Kinds - (1 + 1 + 1 + 1 + 1):
                {
                    host.Focus(Column.Children[step.First % Column.Children.Count]);
                    _canvas.ScrollTo(step.First, step.Second);
                    host.Resize(new(0, 0, step.First, step.Second));
                    break;
                }

                default:
                {
                    Ask(host, step);
                    break;
                }
            }
        }
    }

    /// <summary>One step.</summary>
    /// <param name="Kind">What happens.</param>
    /// <param name="First">Chooses a layer or an element.</param>
    /// <param name="Second">Chooses the rest.</param>
    private sealed record Step(int Kind, int First, int Second);
}
