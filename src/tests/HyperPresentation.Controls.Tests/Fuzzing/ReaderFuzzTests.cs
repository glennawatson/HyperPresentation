// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Conventions;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>A screen reader and a user acting together on canvases, tabs, choices, lists, tables and fields.</summary>
public sealed class ReaderFuzzTests
{
    /// <summary>The most parts of a canvas tree.</summary>
    private const int MostParts = 5;

    /// <summary>The most steps.</summary>
    private const int MostSteps = 40;

    /// <summary>The kinds of step.</summary>
    private const int Kinds = 12;

    /// <summary>The largest number a step carries.</summary>
    private const int Choices = 1000;

    /// <summary>The width of the window.</summary>
    private const int Width = 420;

    /// <summary>The height of the window.</summary>
    private const int Height = 900;

    /// <summary>The keys that choose.</summary>
    private static readonly Key[] Keys =
    [
        Key.Tab, Key.Enter, Key.Space, Key.Escape, Key.Up, Key.Down, Key.Left, Key.Right, Key.Home, Key.End, Key.Back, Key.Delete, Key.PageDown, Key.PageUp, Key.A, Key.F4,
    ];

    /// <summary>Gets one step.</summary>
    private static Gen<Step> Steps { get; } = Gen.Select(Gen.Int[0, Kinds - 1], Gen.Int[0, Choices], Gen.Int[0, Choices], static (kind, first, second) => new Step(kind, first, second));

    /// <summary>Verifies any run of a reader's and a user's actions over any canvas tree keeps the published tree readable.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyReaderAndUser_KeepTheTreeReadable()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, Choices].Array[0, MostParts], Steps.Array[1, MostSteps], Gen.Int[0, Choices]).Sample(
            (parts, steps, setup) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return Run(parts, steps, setup);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Takes steps against a window of elements a reader follows.</summary>
    /// <param name="parts">The canvas tree.</param>
    /// <param name="steps">The steps.</param>
    /// <param name="setup">Chooses the elements' settings.</param>
    /// <returns><see langword="true"/> when the root stayed readable.</returns>
    private static bool Run(int[] parts, Step[] steps, int setup)
    {
        using var window = new FakeWindow(Width, Height);
        using var column = new Column();
        var tree = new FuzzCanvasTree(parts);
        var stage = Stage.Build(column, tree, setup);
        using var ui = UiWindow.Attach(window, column, new("Reader", Width, Height));
        ui.Host.Conventions = setup % (1 + 1) == 0 ? InputConventions.MacOS : InputConventions.Windows;
        ui.Draw();
        var readable = true;
        foreach (var step in steps)
        {
            Refusals.Allow(() => Take(window, ui, stage, tree, step));
            ui.Draw();
            readable &= !ui.IsOpen || window.Tree?.Get(window.Tree.RootId) is not null;
        }

        return readable;
    }

    /// <summary>Takes one step.</summary>
    /// <param name="window">The window.</param>
    /// <param name="ui">The running tree.</param>
    /// <param name="stage">The elements.</param>
    /// <param name="tree">The canvas tree.</param>
    /// <param name="step">The step.</param>
    private static void Take(FakeWindow window, UiWindow ui, Stage stage, FuzzCanvasTree tree, Step step)
    {
        switch (step.Kind)
        {
            case 0 or 1:
            {
                Read(window, step);
                break;
            }

            case 1 + 1:
            {
                Point(window, ui, step);
                break;
            }

            case 1 + 1 + 1:
            {
                Send(ui, new(WindowEventKind.KeyDown, 0, 0, (uint)Keys[step.Second % Keys.Length], (uint)(step.First % Kinds)));
                break;
            }

            case 1 + 1 + 1 + 1:
            {
                Send(ui, new(WindowEventKind.TextInput, 0, 0, (uint)(' ' + (step.Second % ('z' - ' '))), 0));
                break;
            }

            case 1 + 1 + 1 + 1 + 1:
            {
                tree.Raise((AccessibleChangeKind)(step.First % Kinds), (step.Second % (MostParts + (1 + 1))) - 1);
                break;
            }

            default:
            {
                stage.Change(ui, tree, step);
                break;
            }
        }
    }

    /// <summary>Sends one window event.</summary>
    /// <param name="ui">The running tree.</param>
    /// <param name="windowEvent">The event.</param>
    private static void Send(UiWindow ui, in WindowEvent windowEvent) => _ = ElementInput.Handle(ui.Host, windowEvent);

    /// <summary>Has a reader act on a published part.</summary>
    /// <param name="window">The window.</param>
    /// <param name="step">The step.</param>
    private static void Read(FakeWindow window, Step step)
    {
        if (window.Tree is not { } published)
        {
            return;
        }

        if (Parts(published) is not { Count: > 0 } parts)
        {
            return;
        }

        var node = parts[step.First % parts.Count];
        _ = published.Get(step.Second);
        _ = (step.Second % Kinds) switch
        {
            0 or 1 or 1 + 1 => published.DoAction(node.Id, step.Second % (1 + 1)),
            1 + 1 + 1 => published.Focus(node.Id),
            1 + 1 + 1 + 1 => published.SetCaret(node.Id, step.Second % MostParts),
            1 + 1 + 1 + 1 + 1 => published.HitTest(node.Bounds.X + (step.Second % Math.Max(1, node.Bounds.Width)), node.Bounds.Y + (step.First % Math.Max(1, node.Bounds.Height))) >= 0,
            _ => published.FocusedId >= 0,
        };
    }

    /// <summary>Gets every published part.</summary>
    /// <param name="tree">The tree.</param>
    /// <returns>The parts.</returns>
    private static List<AccessibleNode> Parts(IAccessibleTree tree)
    {
        var parts = new List<AccessibleNode>();
        var waiting = new Stack<int>();
        waiting.Push(tree.RootId);
        while (waiting.TryPop(out var id))
        {
            if (tree.Get(id) is not { } node)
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

    /// <summary>Presses, drags and releases at or near a published part.</summary>
    /// <param name="window">The window.</param>
    /// <param name="ui">The running tree.</param>
    /// <param name="step">The step.</param>
    private static void Point(FakeWindow window, UiWindow ui, Step step)
    {
        var parts = window.Tree is { } published ? Parts(published) : [];
        var bounds = parts.Count > 0 ? parts[step.First % parts.Count].Bounds : default;
        var x = bounds.X + (step.Second % Math.Max(1, bounds.Width));
        var y = bounds.Y + (bounds.Height / (1 + 1));
        var button = (uint)(step.Second % Kinds == 0 ? PointerButtons.Right : PointerButtons.Left);
        Send(ui, new(WindowEventKind.PointerDown, x, y, button, 0));
        ui.Draw();
        Send(ui, new(WindowEventKind.PointerMoved, x + (step.First % Kinds) - (Kinds / (1 + 1)), y + (step.Second % Kinds), button, 0));
        ui.Draw();
        Send(ui, new(WindowEventKind.PointerUp, x, y, button, 0));
    }

    /// <summary>The elements of a run.</summary>
    private sealed class Stage
    {
        /// <summary>The masks a field may have.</summary>
        private static readonly string[] Masks = [string.Empty, "00/00", "LL-aa", "&&&", "99 ?? AA", "\\0#C"];

        /// <summary>The canvas.</summary>
        private readonly Canvas _canvas;

        /// <summary>The column.</summary>
        private readonly Column _column;

        /// <summary>The field.</summary>
        private readonly TextField _field;

        /// <summary>The dialog.</summary>
        private readonly Dialog _dialog = new() { Title = "Asked" };

        /// <summary>Initializes a new instance of the <see cref="Stage"/> class.</summary>
        /// <param name="column">The column.</param>
        /// <param name="canvas">The canvas.</param>
        /// <param name="field">The field.</param>
        private Stage(Column column, Canvas canvas, TextField field)
        {
            _column = column;
            _canvas = canvas;
            _field = field;
        }

        /// <summary>Fills a column.</summary>
        /// <param name="column">The column.</param>
        /// <param name="tree">The canvas tree.</param>
        /// <param name="setup">Chooses the settings.</param>
        /// <returns>The elements.</returns>
        internal static Stage Build(Column column, FuzzCanvasTree tree, int setup)
        {
            var canvas = new Canvas { AccessibleContent = setup % (1 + 1 + 1) == 0 ? null : tree, IsFocusable = true, Label = "Drawing" };
            var field = new TextField { Kind = (TextFieldKind)(setup % (1 + 1 + 1)), Mask = Masks[setup % Masks.Length], Text = "12", Suggestions = ["one", "two", "twelve"] };
            var tabs = new TabView();
            for (var i = 0; i < 1 + 1 + 1; i++)
            {
                var page = new TabPage { Header = "Page", IsEnabled = i != setup % (1 + 1 + 1 + 1) };
                page.Add(new RadioButton { Text = "First", GroupName = "a" });
                page.Add(new RadioButton { Text = "Other", GroupName = (setup & (1 + 1)) == 0 ? "a" : "b" });
                page.Add(new RadioButton { Text = "Off", GroupName = "a", IsEnabled = false });
                tabs.Add(page);
            }

            var split = new SplitView();
            split.Add(new Label { Text = "Left" });
            split.Add(new Label { Text = "Right" });
            column.Add(canvas);
            column.Add(tabs);
            column.Add(field);
            column.Add(new ComboBox { Items = (setup & (1 + 1 + 1 + 1)) == 0 ? [] : ["Ant", "Bee", "Cat"] });
            column.Add(new Table { Columns = ["Name", "Size"], Rows = [["a", "1"], ["b", "2"]] });
            column.Add(split);
            return new(column, canvas, field);
        }

        /// <summary>Does what an app does.</summary>
        /// <param name="ui">The running tree.</param>
        /// <param name="tree">The canvas tree.</param>
        /// <param name="step">The step.</param>
        internal void Change(UiWindow ui, FuzzCanvasTree tree, Step step)
        {
            switch (step.Kind)
            {
                case Kinds - 1:
                {
                    _canvas.AccessibleContent = (step.Second % (1 + 1 + 1)) switch
                    {
                        0 => null,
                        1 => tree,
                        _ => new FuzzCanvasTree([0, step.First]),
                    };
                    break;
                }

                case Kinds - (1 + 1):
                {
                    _ = _column.Remove(_canvas);
                    if (step.Second % (1 + 1) == 0)
                    {
                        _column.Add(_canvas);
                    }

                    break;
                }

                case Kinds - (1 + 1 + 1):
                {
                    _canvas.IsEnabled = step.Second % (1 + 1) == 0;
                    _field.Mask = Masks[step.Second % Masks.Length];
                    break;
                }

                case Kinds - (1 + 1 + 1 + 1):
                {
                    ui.Host.ShowDialog(_dialog);
                    ui.Host.ShowToast("Saved", InfoKind.Success, TimeSpan.FromSeconds(step.First % (1 + 1)));
                    break;
                }

                case Kinds - (1 + 1 + 1 + 1 + 1) when step.Second % Kinds == 0:
                {
                    // A toast shown or run out after the window closed asks for nothing.
                    ui.Dispose();
                    ui.Host.ShowToast("Closed", InfoKind.Warning, TimeSpan.Zero);
                    _ = ui.Host.ExpireToast();
                    break;
                }

                default:
                {
                    _ = ui.Host.CloseDialog(_dialog);
                    break;
                }
            }
        }
    }

    /// <summary>One step.</summary>
    /// <param name="Kind">What happens.</param>
    /// <param name="First">Chooses a part.</param>
    /// <param name="Second">Chooses the rest.</param>
    private sealed record Step(int Kind, int First, int Second);
}
