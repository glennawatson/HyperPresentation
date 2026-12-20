// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Text;
using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Fills in forms: suggestions, masks, radio groups, time pickers, tables, menus and a scrolling canvas.</summary>
public sealed class FormFuzzTests
{
    /// <summary>The most steps.</summary>
    private const int MostSteps = 40;

    /// <summary>The kinds of step.</summary>
    private const int Kinds = 14;

    /// <summary>The kind of step that takes a suggestion.</summary>
    private const int Suggest = 14;

    /// <summary>The kind of step that drags a scroll bar.</summary>
    private const int DragBar = 15;

    /// <summary>The kind of step that walks a tree or edits text with the keyboard.</summary>
    private const int Walk = 16;

    /// <summary>The kind of step that drags a column edge, picks from a drop-down or scrolls a long menu.</summary>
    private const int Reach = 17;

    /// <summary>The largest number a step carries.</summary>
    private const int Choices = 2000;

    /// <summary>The narrowest window.</summary>
    private const int Narrowest = 120;

    /// <summary>The widest window.</summary>
    private const int Widest = 700;

    /// <summary>The height of the window, tall enough that everything in the form is on screen.</summary>
    private const int Height = 1400;

    /// <summary>The keys pressed.</summary>
    private static readonly Key[] Keys =
    [
        Key.Tab, Key.Enter, Key.Space, Key.Escape, Key.Up, Key.Down, Key.Left, Key.Right, Key.Home, Key.End, Key.Back, Key.Delete, Key.PageDown, Key.PageUp, Key.A, Key.F4, Key.F10, Key.F, Key.E,
    ];

    /// <summary>Gets one step.</summary>
    private static Gen<Step> Steps { get; } = Gen.Select(Gen.Int[0, Reach], Gen.Int[0, Choices], Gen.Int[0, Choices], static (kind, first, second) => new Step(kind, first, second));

    /// <summary>Verifies any way of filling in a form keeps the window drawing and its chosen values in range.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyFillingIn_KeepsChoicesInRange()
    {
        var checkedCases = 0;
        Gen.Select(Steps.Array[1, MostSteps], Gen.Int[0, Choices], Gen.Int[Narrowest, Widest]).Sample(
            (steps, setup, width) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return Run(steps, setup, width);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Takes steps against a form.</summary>
    /// <param name="steps">The steps.</param>
    /// <param name="setup">Chooses the settings.</param>
    /// <param name="width">The window width.</param>
    /// <returns><see langword="true"/> when every choice stayed in range.</returns>
    private static bool Run(Step[] steps, int setup, int width)
    {
        using var window = new FakeWindow(width, Height >> (setup % (1 + 1 + 1) == 0 ? 1 : 0)) { HasBridge = true };
        using var form = new Form(setup);
        using var ui = UiWindow.Attach(window, form.Column, new("Form", width, Height));
        ui.Host.OpenMenusOnHover = setup % (1 + 1) == 0;
        ui.Draw();
        var inRange = true;
        foreach (var step in steps)
        {
            Refusals.Allow(() => Take(ui, form, step));
            Refusals.Allow(ui.Draw);
            var over = form.Elements[step.Second % form.Elements.Length].Bounds;
            window.PointerMoved.OnNext(new((int)(over.X + (step.First % Math.Max(1, over.Width))), (int)(over.Y + (step.Second % Math.Max(1, over.Height))), PointerButtons.None, KeyModifiers.None));
            ui.Title = step.Kind == 0 ? "Filled" : ui.Title;
            inRange &= form.Radios.SelectedIndex < form.Radios.Children.Count && form.Table.SelectedIndex < form.Table.Rows.Count;
        }

        return inRange;
    }

    /// <summary>Takes one step.</summary>
    /// <param name="ui">The running tree.</param>
    /// <param name="form">The form.</param>
    /// <param name="step">The step.</param>
    private static void Take(UiWindow ui, Form form, Step step)
    {
        var element = form.Elements[step.First % form.Elements.Length];
        switch (step.Kind)
        {
            case 0:
            {
                ui.Host.Focus(element);
                break;
            }

            case 1 or 1 + 1:
            {
                _ = ElementInput.KeyDown(ui.Host, new(Keys[step.Second % Keys.Length], step.First % (1 + 1) == 0 ? KeyModifiers.None : (KeyModifiers)(step.First % Kinds)));
                ui.Draw();
                break;
            }

            case 1 + 1 + 1 or 1 + 1 + 1 + 1:
            {
                const string typed = "onetwl12:ap?";
                _ = ElementInput.TextInput(ui.Host, new(new Rune(typed[step.Second % typed.Length]), KeyModifiers.None));
                ui.Draw();
                break;
            }

            case 1 + 1 + 1 + 1 + 1:
            {
                ElementKinds.Click(ui.Host, element, ElementDriver.MiddleX(element), ElementDriver.MiddleY(element));
                break;
            }

            case 1 + 1 + 1 + 1 + 1 + 1:
            {
                form.Change(ui.Host, step);
                break;
            }

            case Suggest:
            {
                form.TakeSuggestion(ui, step);
                break;
            }

            case DragBar:
            {
                form.DragScrollBar(ui, step);
                break;
            }

            case Walk:
            {
                form.Keyboard(ui, step);
                break;
            }

            case Reach:
            {
                form.ReachInto(ui, step);
                break;
            }

            default:
            {
                Point(ui, element, step);
                break;
            }
        }
    }

    /// <summary>Presses, drags, hovers or scrolls at or near an element, or anywhere.</summary>
    /// <param name="ui">The running tree.</param>
    /// <param name="element">The element.</param>
    /// <param name="step">The step.</param>
    private static void Point(UiWindow ui, IElement element, Step step)
    {
        var bounds = element.Bounds;
        var inside = step.Kind % (1 + 1) == 0;
        var x = inside ? (int)(bounds.X + (step.Second % Math.Max(1, bounds.Width))) : step.Second % Widest;
        var y = inside ? (int)(bounds.Y + (step.First % Math.Max(1, bounds.Height))) : step.First % Height;
        var button = step.Second % Kinds == 0 ? PointerButtons.Right : PointerButtons.Left;
        var held = step.First % (1 + 1 + 1) == 0 ? KeyModifiers.Shift : KeyModifiers.None;
        if (step.Kind == Kinds - 1)
        {
            var across = step.Second % (1 + 1) == 0 ? 0 : (step.Second % Choices) - (Choices >> 1);
            _ = ElementInput.Scrolled(ui.Host, new(across, (step.First % (1 + 1 + 1)) - 1, held));
            ui.Draw();
            _ = ElementInput.Scrolled(ui.Host, new(0, -1, held));
            ui.Draw();
            return;
        }

        _ = ElementInput.PointerMoved(ui.Host, new(x, y, PointerButtons.None, KeyModifiers.None));
        ui.Draw();
        _ = ElementInput.PointerDown(ui.Host, new(x, y, button, held));
        ui.Draw();
        _ = ElementInput.PointerMoved(ui.Host, new(x + (step.First % Widest) - (Widest >> 1), y + (step.Second % Kinds), button, held));
        ui.Draw();
        if (step.Kind == Kinds - (1 + 1))
        {
            return;
        }

        _ = ElementInput.PointerUp(ui.Host, new(x, y, button, held));
        ui.Draw();
    }

    /// <summary>The form of a run.</summary>
    private sealed class Form : IDisposable
    {
        /// <summary>The tallest scroll extent.</summary>
        private const int Extent = 900;

        /// <summary>The masks a field may have.</summary>
        private static readonly string[] Masks = [string.Empty, "00", "LL-00", "&&", "aa?"];

        /// <summary>The popover.</summary>
        private readonly Popover _popover = new();

        /// <summary>The field with suggestions.</summary>
        private readonly TextField _field = new() { Suggestions = ["one", "two", "twelve", "nine", "ten"] };

        /// <summary>The canvas.</summary>
        private readonly Canvas _canvas = new() { IsFocusable = true };

        /// <summary>The tree.</summary>
        private readonly TreeView _tree = new() { Roots = [new("Root", [new("Child", [new("Leaf")])]), new("Other", [new("Below")])] };

        /// <summary>The password field.</summary>
        private readonly TextField _secret = new() { Kind = TextFieldKind.Password, Text = "secret" };

        /// <summary>The long field.</summary>
        private readonly TextField _notes = new() { Kind = TextFieldKind.MultiLine, Text = "one\ntwo" };

        /// <summary>The menu shown on its own.</summary>
        private readonly Menu _context = new();

        /// <summary>The items of the menu that can be ticked.</summary>
        private readonly MenuItem[] _choices =
        [
            new() { Text = "_Small", IsCheckable = true, Group = "size" },
            new() { Text = "_Large", IsCheckable = true, Group = "size", Glyph = GlyphKind.Dot },
            new() { Text = "_Ruler", IsCheckable = true },
            new() { Text = "_Plain", Glyph = GlyphKind.Check, Icon = new PaintedIcon() },
        ];

        /// <summary>A menu longer than the window.</summary>
        private readonly Menu _long = new();

        /// <summary>The drop-down inside the popover.</summary>
        private readonly ComboBox _nested = new() { Items = ["x", "y", "z"] };

        /// <summary>A view that scrolls both ways.</summary>
        private readonly ScrollView _inside = new() { Height = 160 };

        /// <summary>The picker.</summary>
        private readonly TimePicker _picker;

        /// <summary>Initializes a new instance of the <see cref="Form"/> class.</summary>
        /// <param name="setup">Chooses the settings.</param>
        internal Form(int setup)
        {
            _field.Kind = (TextFieldKind)(setup % (1 + 1 + 1));
            _field.Mask = setup % (1 + 1) == 0 ? string.Empty : Masks[setup % Masks.Length];
            _canvas.SetScrollExtent(new(setup % Extent, setup / (1 + 1) % Extent));
            _picker = new(CultureInfo.GetCultureInfo((setup & (1 + 1)) == 0 ? "en-US" : "de-DE"));
            for (var i = 0; i < setup % (1 + 1 + 1 + 1); i++)
            {
                Radios.Add(new RadioButton { Text = "Choice" });
            }

            Radios.Add(new Label { Text = "Between" });
            Radios.Add(new RadioButton { Text = "Last", IsEnabled = (setup & (1 + 1 + 1 + 1)) == 0 });
            var bar = new MenuBar();
            foreach (var title in new[] { "_File", "_Edit" })
            {
                var menu = new MenuItem { Text = title };
                var deeper = new MenuItem { Text = "_Open" };
                deeper.Add(new MenuItem { Text = "_Recent" });
                menu.Add(deeper);
                menu.Add(new MenuItem { Text = "_Exit", IsVisible = (setup & Kinds) == 0 });
                bar.Add(menu);
            }

            _context.Add(new MenuItem { Text = "Sizes", IsHeading = true });
            _context.Add(new MenuItem { IsSeparator = true });
            foreach (var choice in _choices)
            {
                _context.Add(choice);
            }

            var split = new SplitView { IsStacked = (setup & (1 + 1)) == 0 };
            split.Add(new Label { Text = "Above" });
            split.Add(new Label { Text = "Below" });
            Column.Add(split);
            Column.Add(new StepIndicator { Steps = ["Cart", "Address", "Pay"], Current = setup % (1 + 1 + 1), IsLinear = (setup & (1 + 1 + 1 + 1)) == 0 });
            Column.Add(Buttons((setup & 1) == 0));
            Column.Add(new RichLabel { Text = "[open the guide](guide) or [the notes](notes)" });
            Column.Add(_secret);
            Column.Add(_notes);
            var submenu = new MenuItem { Text = "_More" };
            submenu.Add(new MenuItem { Text = "_Deeper" });
            _long.Add(submenu);
            for (var i = 0; i < Height / Kinds; i++)
            {
                _long.Add(new MenuItem { Text = "Entry" });
            }

            _popover.Add(_nested);
            FillScrollView();
            Column.Add(new Tag { Text = "Ripe", IsCheckable = true, IsRemovable = true });
            _popover.Add(new TextField { Suggestions = ["one"] });
            Column.Add(bar);
            Column.Add(_canvas);
            Column.Add(_field);
            Column.Add(Radios);
            Column.Add(_picker);
            Column.Add(Table);
            Column.Add(new ComboBox { Items = setup % Kinds == 0 ? [] : ["Ant", "Bee", "Cat"] });
            Column.Add(_tree);
            Elements = [.. Column.Children, .. Radios.Children, .. _popover.Children, bar.Children[0]];
        }

        /// <summary>Gets the column shown.</summary>
        internal Column Column { get; } = new();

        /// <summary>Gets the radio group.</summary>
        internal RadioGroup Radios { get; } = new();

        /// <summary>Gets the table.</summary>
        internal Table Table { get; } = new() { Columns = ["Name", "Size", "Kind"], Rows = [["a", "1", "x"], ["b", "2", "y"]] };

        /// <summary>Gets the elements steps act on.</summary>
        internal IElement[] Elements { get; }

        /// <inheritdoc/>
        public void Dispose()
        {
            _context.Dispose();
            _long.Dispose();
            _inside.Dispose();
            _popover.Dispose();
            Column.Dispose();
        }

        /// <summary>Types the start of a suggestion, moves through the list and takes or leaves it.</summary>
        /// <param name="ui">The running tree.</param>
        /// <param name="step">The step.</param>
        internal void TakeSuggestion(UiWindow ui, Step step)
        {
            ui.Host.Focus(_field);
            _field.Select(0, _field.Text.Length);
            _ = ElementInput.TextInput(ui.Host, new(new Rune("tnoz"[step.First % (1 + 1 + 1 + 1)]), KeyModifiers.None));
            ui.Draw();
            for (var i = 0; i < step.Second % (1 + 1 + 1); i++)
            {
                _ = ElementInput.KeyDown(ui.Host, new(step.First % (1 + 1 + 1) == 0 ? Key.Up : Key.Down, KeyModifiers.None));
                ui.Draw();
            }

            Key[] endings = [Key.Enter, Key.Escape, Key.Tab, Key.Space];
            _ = ElementInput.KeyDown(ui.Host, new(endings[step.Second % endings.Length], KeyModifiers.None));
            ui.Draw();
        }

        /// <summary>Walks the tree, or edits a field with the clipboard, by keyboard; or chooses in a menu.</summary>
        /// <param name="ui">The running tree.</param>
        /// <param name="step">The step.</param>
        internal void Keyboard(UiWindow ui, Step step)
        {
            switch (step.First % (1 + 1 + 1))
            {
                case 0:
                {
                    ui.Host.Focus(_tree);
                    Key[] moves = [Key.Left, Key.Right, Key.Down, Key.Up, Key.Space, Key.Enter];
                    var turn = step.Second;
                    for (var i = 0; i < 1 + 1 + 1; i++)
                    {
                        _ = ElementInput.KeyDown(ui.Host, new(moves[turn % moves.Length], KeyModifiers.None));
                        ui.Draw();
                        turn /= moves.Length;
                    }

                    var bounds = _tree.Bounds;
                    _ = ElementInput.PointerDown(ui.Host, new((int)bounds.X + (step.Second % (Kinds + Kinds)), (int)bounds.Y + (step.Second % Kinds) + Kinds, PointerButtons.Left, KeyModifiers.None));
                    ui.Draw();
                    break;
                }

                case 1:
                {
                    var field = step.Second % (1 + 1) == 0 ? _secret : _notes;
                    ui.Host.Focus(field);
                    field.Select(0, step.Second % (field.Text.Length + 1));
                    Key[] edits = [Key.C, Key.X, Key.V, Key.A];
                    var held = step.First % (1 + 1) == 0 ? KeyModifiers.Control : KeyModifiers.Meta;
                    _ = ElementInput.KeyDown(ui.Host, new(edits[step.Second % edits.Length], held));
                    ui.Draw();
                    _ = ElementInput.KeyDown(ui.Host, new(edits[step.Second / edits.Length % edits.Length], held));
                    ui.Draw();
                    break;
                }

                default:
                {
                    _choices[step.Second % _choices.Length].Click();
                    ui.Host.ShowMenu(_context, step.Second % Narrowest, step.First % Narrowest);
                    _ = ElementInput.PointerMoved(ui.Host, new((step.Second % Narrowest) + Kinds, (step.First % Narrowest) + (step.Second % Extent), PointerButtons.None, KeyModifiers.None));
                    ui.Draw();
                    break;
                }
            }
        }

        /// <summary>Drags a column edge, picks from a drop-down inside a popover, or scrolls and goes back in a long menu.</summary>
        /// <param name="ui">The running tree.</param>
        /// <param name="step">The step.</param>
        internal void ReachInto(UiWindow ui, Step step)
        {
            switch (step.First % (1 + 1 + 1 + 1))
            {
                case 0:
                {
                    DragColumn(ui, step);
                    break;
                }

                case 1 + 1:
                {
                    Scroll(ui, step);
                    break;
                }

                case 1:
                {
                    PickInPopover(ui, step);
                    break;
                }

                default:
                {
                    ui.Host.OpenMenusOnHover = step.First % (1 + 1) == 0;
                    ui.Host.ShowMenu(_long, 1, 1);
                    ui.Draw();
                    _ = ElementInput.PointerMoved(ui.Host, new(Kinds, step.Second % Height, PointerButtons.None, KeyModifiers.None));
                    ui.Draw();
                    _ = ElementInput.Scrolled(ui.Host, new(0, (step.First % (1 + 1 + 1 + 1 + 1)) - (1 + 1), KeyModifiers.None));
                    ui.Draw();
                    _ = ElementInput.PointerDown(ui.Host, new(Kinds, step.First % Narrowest, PointerButtons.Left, KeyModifiers.None));
                    ui.Draw();
                    _ = ElementInput.PointerUp(ui.Host, new(Kinds, step.First % Narrowest, PointerButtons.Left, KeyModifiers.None));
                    ui.Draw();
                    _ = ElementInput.PointerDown(ui.Host, new(Kinds, step.Second % Narrowest, PointerButtons.Left, KeyModifiers.None));
                    ui.Draw();
                    break;
                }
            }
        }

        /// <summary>Drags along an edge of the canvas, where its scroll bars are.</summary>
        /// <param name="ui">The running tree.</param>
        /// <param name="step">The step.</param>
        internal void DragScrollBar(UiWindow ui, Step step)
        {
            _canvas.IsEnabled = true;
            var bounds = _canvas.Bounds;
            var upright = step.First % (1 + 1) == 0;
            var x = (int)(upright ? bounds.Right - 1 - (step.First % (1 + 1 + 1)) : bounds.X + (step.Second % Math.Max(1, bounds.Width)));
            var y = (int)(upright ? bounds.Y + (step.Second % Math.Max(1, bounds.Height)) : bounds.Bottom - 1 - (step.First % (1 + 1 + 1)));
            _ = ElementInput.PointerDown(ui.Host, new(x, y, PointerButtons.Left, KeyModifiers.None));
            ui.Draw();
            _canvas.IsEnabled = step.Second % (1 + 1 + 1) != 0;
            _ = ElementInput.PointerMoved(ui.Host, new(x + (step.Second % Kinds), y + (step.First % Kinds), PointerButtons.Left, KeyModifiers.None));
            ui.Draw();
            _ = ElementInput.PointerUp(ui.Host, new(x, y, PointerButtons.Left, KeyModifiers.None));
            ui.Draw();
        }

        /// <summary>Does what an app does.</summary>
        /// <param name="host">The host.</param>
        /// <param name="step">The step.</param>
        internal void Change(ElementHost host, Step step)
        {
            switch (step.Second % (1 + 1 + 1 + 1 + 1 + 1 + 1))
            {
                case 0:
                {
                    LayoutRect place = new(step.First % Widest, step.First % Height, 1, 1);
                    host.ShowPopover(_popover, place);
                    break;
                }

                case 1:
                {
                    Radios.SelectedIndex = (step.First % Kinds) - 1;
                    break;
                }

                case 1 + 1:
                {
                    _picker.Time = step.First % (1 + 1) == 0 ? null : new TimeOnly(step.First % (Kinds + Kinds - (1 + 1 + 1 + 1)), 1);
                    break;
                }

                case 1 + 1 + 1:
                {
                    _canvas.SetScrollExtent(new(step.First, step.First % Extent));
                    _canvas.ScrollTo(step.First, step.First);
                    break;
                }

                case 1 + 1 + 1 + 1:
                {
                    Table.Rows = step.First % (1 + 1) == 0 ? [] : [["c", "3", "z"]];
                    Table.Columns = step.First % Kinds == 0 ? ["Only"] : Table.Columns;
                    host.Clipboard = (step.First & Kinds) == 0 ? null : host.Clipboard;
                    break;
                }

                case 1 + 1 + 1 + 1 + 1:
                {
                    _field.Edit(string.Empty, 0);
                    _field.Suggestions = step.First % (1 + 1) == 0 ? [] : ["one", "only"];
                    break;
                }

                default:
                {
                    host.CloseAllPopups();
                    break;
                }
            }
        }

        /// <summary>Makes a row of dialog buttons.</summary>
        /// <param name="twoDefaults">Whether a second button is a default one.</param>
        /// <returns>The buttons.</returns>
        private static DialogButtons Buttons(bool twoDefaults)
        {
            var buttons = new DialogButtons();
            buttons.Add(new Button { Text = "Ok", IsDefault = true });
            buttons.Add(new Button { Text = "Cancel" });
            buttons.Add(new Button { Text = "Apply", IsDefault = twoDefaults });
            return buttons;
        }

        /// <summary>Puts a wide row, a long list and many buttons in the scroll view, and the view in the column.</summary>
        private void FillScrollView()
        {
            var wide = new Row();
            for (var i = 0; i < Kinds; i++)
            {
                wide.Add(new Button { Text = "Across the view" });
            }

            _inside.Add(wide);
            _inside.Add(new ListView { Items = [.. Enumerable.Repeat("Row", Kinds + Kinds)], VisibleRows = 1 + 1 + 1, IsMultiSelect = true });
            _inside.Add(new Table { Columns = ["Name"], Rows = [.. Enumerable.Repeat<IReadOnlyList<string>>(["r"], Kinds + Kinds)], Height = Height >> (1 + 1 + 1 + 1) });
            _inside.Add(new TextField { Kind = TextFieldKind.MultiLine, Text = new('\n', Kinds + Kinds), Rows = 1 + 1 });
            for (var i = 0; i < Kinds; i++)
            {
                _inside.Add(new Button { Text = "Down the view" });
            }

            Column.Add(_inside);
        }

        /// <summary>Feels along the table's header for a column edge, drags it, then changes the window's width.</summary>
        /// <param name="ui">The running tree.</param>
        /// <param name="step">The step.</param>
        private void DragColumn(UiWindow ui, Step step)
        {
            var bounds = Table.Bounds;
            var y = (int)bounds.Y + (step.Second % Kinds);
            var x = (int)bounds.X + (step.Second % Narrowest);
            while (Table.HoverEdge < 0 && x < bounds.Right)
            {
                _ = ElementInput.PointerMoved(ui.Host, new(x, y, PointerButtons.None, KeyModifiers.None));
                ui.Draw();
                x += 1 + 1 + 1;
            }

            _ = ElementInput.PointerDown(ui.Host, new(x, y, PointerButtons.Left, KeyModifiers.None));
            ui.Draw();
            _ = ElementInput.PointerMoved(ui.Host, new(x + (step.Second % Narrowest) - (Narrowest >> 1), y, PointerButtons.Left, KeyModifiers.None));
            ui.Draw();
            Table.Columns = step.Second % Kinds == 0 ? ["Only"] : Table.Columns;
            _ = ElementInput.PointerMoved(ui.Host, new(x + Kinds, y, PointerButtons.Left, KeyModifiers.None));
            ui.Draw();
            _ = ElementInput.PointerUp(ui.Host, new(x, y, PointerButtons.Left, KeyModifiers.None));
            ui.Draw();
            ui.Host.Resize(new(0, 0, step.Second % Widest, Height));
            ui.Draw();
        }

        /// <summary>Scrolls over something in the scroll view, or moves the focus to it.</summary>
        /// <param name="ui">The running tree.</param>
        /// <param name="step">The step.</param>
        private void Scroll(UiWindow ui, Step step)
        {
            var row = (IPanel)_inside.Children[0];
            var target = (step.Second % (1 + 1 + 1)) switch
            {
                0 => row.Children[step.First % row.Children.Count],
                1 => _inside.Children[1 + (step.First % (1 + 1 + 1))],
                _ => _inside.Children[step.Second % _inside.Children.Count],
            };
            if (step.First % (1 + 1) == 0)
            {
                ui.Host.Focus(target);
                ui.Draw();
                ElementScrolling.IntoView(ui.Host, target);
            }

            if (step.Second % (1 + 1) == 0)
            {
                ui.Host.CloseAllPopups();
            }

            var x = (int)Math.Max(0, target.Bounds.X) + Kinds;
            _ = ElementInput.PointerMoved(ui.Host, new(x, (int)ElementDriver.MiddleY(target), PointerButtons.None, KeyModifiers.None));
            ui.Draw();
            var notches = (step.Second % (1 + 1 + 1 + 1 + 1)) - (1 + 1);
            var across = step.First % Kinds == 0;
            _ = ElementInput.Scrolled(ui.Host, new(across ? notches : 0, across ? 0 : notches, step.Second % Kinds == 0 ? KeyModifiers.Shift : KeyModifiers.None));
            ui.Draw();
        }

        /// <summary>Opens the popover's drop-down and presses in it, beside it or outside everything.</summary>
        /// <param name="ui">The running tree.</param>
        /// <param name="step">The step.</param>
        private void PickInPopover(UiWindow ui, Step step)
        {
            ui.Host.ShowPopover(_popover, Table);
            ui.Draw();
            ElementKinds.Click(ui.Host, _nested, ElementDriver.MiddleX(_nested), ElementDriver.MiddleY(_nested));
            ui.Draw();
            var x = step.Second % (1 + 1) == 0 ? (int)ElementDriver.MiddleX(_nested) : step.Second % Widest;
            var y = (int)_nested.Bounds.Bottom + (step.First % Narrowest) - Kinds;
            _ = ElementInput.PointerMoved(ui.Host, new(x, y, PointerButtons.None, KeyModifiers.None));
            ui.Draw();
            _ = ElementInput.KeyDown(ui.Host, new(step.Second % (1 + 1) == 0 ? Key.Down : Key.Up, KeyModifiers.None));
            ui.Draw();
            _ = ElementInput.PointerDown(ui.Host, new(x, y, PointerButtons.Left, KeyModifiers.None));
            ui.Draw();
            _ = ElementInput.PointerUp(ui.Host, new(x, y, PointerButtons.Left, KeyModifiers.None));
            ui.Draw();
        }
    }

    /// <summary>One step.</summary>
    /// <param name="Kind">What happens.</param>
    /// <param name="First">Chooses an element.</param>
    /// <param name="Second">Chooses the rest.</param>
    private sealed record Step(int Kind, int First, int Second);
}
