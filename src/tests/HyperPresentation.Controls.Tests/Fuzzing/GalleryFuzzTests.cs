// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives.Disposables;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Builds nested trees of any elements, asks each what it is, and uses them.</summary>
public sealed class GalleryFuzzTests
{
    /// <summary>The most elements in a tree.</summary>
    private const int MostElements = 10;

    /// <summary>The most steps taken against a tree.</summary>
    private const int MostSteps = 16;

    /// <summary>The kinds of step.</summary>
    private const int Kinds = 12;

    /// <summary>The largest number a step carries.</summary>
    private const int Choices = 1000;

    /// <summary>The widest window.</summary>
    private const int Widest = 500;

    /// <summary>The tallest window.</summary>
    private const int Tallest = 600;

    /// <summary>The elements which hold other elements.</summary>
    private static readonly Func<IElement>[] Holders =
    [
        static () => new Accordion(),
        static () => new Card(),
        static () => new Carousel(),
        static () => new Column(),
        static () => new Dialog(),
        static () => new DockPanel(),
        static () => new Expander(),
        static () => new Grid(),
        static () => new Group(),
        static () => new Menu(),
        static () => new MenuBar(),
        static () => new NavigationView(),
        static () => new Popover(),
        static () => new RadioGroup(),
        static () => new Row(),
        static () => new ScrollView(),
        static () => new SplitView(),
        static () => new StatusBar(),
        static () => new TabPage(),
        static () => new TabView(),
        static () => new ToolBar(),
        static () => new WrapPanel(),
    ];

    /// <summary>The elements which hold nothing, each with something to show.</summary>
    private static readonly Func<IElement>[] Leaves =
    [
        static () => new Badge { Text = "3" },
        static () => new Button { Text = "Save" },
        static () => new CalendarView(),
        static () => new CheckBox { Text = "Wrap lines" },
        static () => new ColorPicker(),
        static () => new ComboBox { Items = ["Day", "Week"] },
        static () => new DatePicker(),
        static () => new Label { Text = "Name" },
        static () => new Link { Text = "More" },
        static () => new ListView { Items = ["Reading", "Comfort"] },
        static () => new MenuButton { Text = "Open" },
        static () => new MenuItem { Text = "Copy" },
        static () => new NumberBox(),
        static () => new RadioButton { Text = "Large" },
        static () => new Slider(),
        static () => new Switch { Text = "Sounds" },
        static () => new Table { Columns = ["Name"], Rows = [["Guide"]] },
        static () => new TextField { Text = "notes" },
        static () => new TimePicker(),
        static () => new TreeView { Roots = [new("Chapter", [new("Notes")])] },
    ];

    /// <summary>Gets one element: a holder now and then, so trees nest.</summary>
    private static Gen<Planned> Elements { get; } = Gen.Select(
        Gen.Frequency((FuzzCounts.Rare, Gen.OneOf(Holders)), (FuzzCounts.Rare + FuzzCounts.Rare, Gen.OneOf(Leaves))),
        Gen.Int[0, MostElements],
        static (make, parent) => new Planned(make, parent));

    /// <summary>Gets one step.</summary>
    private static Gen<Step> Steps { get; } = Gen.Select(Gen.Int[0, Kinds - 1], Gen.Int[0, Choices], Gen.Int[0, Choices], static (kind, first, second) => new Step(kind, first, second));

    /// <summary>Verifies any tree of elements answers questions about itself, takes input and draws, with a screen reader following.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyTreeOfElements_CanBeAskedAndUsed()
    {
        var checkedCases = 0;
        Gen.Select(Elements.Array[1, MostElements], Steps.Array[0, MostSteps], Gen.Int[1, Widest], Gen.Int[1, Tallest]).Sample(
            (planned, steps, width, height) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                Run(planned, steps, width, height);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Builds a tree and takes steps against it.</summary>
    /// <param name="planned">The elements.</param>
    /// <param name="steps">The steps.</param>
    /// <param name="width">The window width.</param>
    /// <param name="height">The window height.</param>
    private static void Run(Planned[] planned, Step[] steps, int width, int height)
    {
        using var window = new FakeWindow(width, height) { HasBridge = true };
        using var root = new Column();
        var built = Build(root, planned);
        using var ui = UiWindow.Attach(window, root, new("Gallery", width, height));
        ui.Draw();
        var heard = 0;
        using var listening = new MultipleDisposable();
        foreach (var element in built)
        {
            listening.Add(Listening.To(element, () => heard++));
        }

        foreach (var step in steps)
        {
            var element = built[step.First % built.Count];
            Refusals.Allow(() => Take(window, ui, element, step));
            Refusals.Allow(ui.Draw);
        }
    }

    /// <summary>Adds the elements, each under an earlier one that holds others, or under the root.</summary>
    /// <param name="root">The root.</param>
    /// <param name="planned">The elements.</param>
    /// <returns>The elements built.</returns>
    private static List<IElement> Build(Column root, Planned[] planned)
    {
        var built = new List<IElement>();
        var panels = new List<IPanel> { root };
        foreach (var plan in planned)
        {
            var element = plan.Make();
            var parent = panels[plan.Parent % panels.Count];
            Refusals.Allow(() => parent.Add(element));
            if (element.Parent is null && !ReferenceEquals(parent, root))
            {
                Refusals.Allow(() => root.Add(element));
            }

            built.Add(element);
            if (element is IPanel panel)
            {
                panels.Add(panel);
            }
        }

        return built;
    }

    /// <summary>Takes one step.</summary>
    /// <param name="window">The window.</param>
    /// <param name="ui">The running tree.</param>
    /// <param name="element">The element.</param>
    /// <param name="step">The step.</param>
    private static void Take(FakeWindow window, UiWindow ui, IElement element, Step step)
    {
        var x = step.Second % Widest;
        var y = step.First % Tallest;
        switch (step.Kind)
        {
            case 0:
            {
                Ask(ui.Host.Look, element);
                break;
            }

            case 1:
            {
                _ = ElementKinds.Act(element);
                break;
            }

            case 1 + 1:
            {
                ElementKinds.Click(ui.Host, element, x, y);
                _ = ElementKinds.Hover(ui.Host, element, ElementDriver.MiddleX(element), ElementDriver.MiddleY(element));
                ElementKinds.Leave(element);
                break;
            }

            case 1 + 1 + 1:
            {
                _ = ElementKinds.Key(ui.Host, element, (Key)(step.Second % (int)Key.F12), (KeyModifiers)(step.First % Kinds));
                _ = ElementKinds.Type(element, new(' ' + (step.Second % ('z' - ' '))));
                break;
            }

            case 1 + 1 + 1 + 1:
            {
                ui.Host.Focused = element;
                _ = ElementInput.Handle(ui.Host, new(WindowEventKind.KeyDown, 0, 0, (uint)(step.Second % (int)Key.F12), (uint)(step.First % Kinds)));
                break;
            }

            case 1 + 1 + 1 + 1 + 1:
            {
                Read(window, step);
                break;
            }

            default:
            {
                Point(ui, element, step);
                break;
            }
        }
    }

    /// <summary>Asks an element everything.</summary>
    /// <param name="look">The look.</param>
    /// <param name="element">The element.</param>
    private static void Ask(ControlLook look, IElement element)
    {
        _ = ElementKinds.Measure(look, element);
        _ = ElementKinds.Stretches(element);
        _ = ElementKinds.TakesKeyboard(element);
        _ = ElementKinds.Role(element);
        _ = ElementKinds.NameOf(element);
        _ = ElementKinds.ValueOf(element);
        _ = ElementKinds.States(element);
        _ = ElementKinds.Actions(element);
    }

    /// <summary>Has a screen reader act on a published part.</summary>
    /// <param name="window">The window.</param>
    /// <param name="step">The step.</param>
    private static void Read(FakeWindow window, Step step)
    {
        if (window.Tree is not { } published)
        {
            return;
        }

        var waiting = new Stack<int>();
        waiting.Push(published.RootId);
        var at = step.Second % MostElements;
        while (waiting.TryPop(out var id))
        {
            if (published.Get(id) is not { } node)
            {
                continue;
            }

            foreach (var child in node.Children)
            {
                waiting.Push(child);
            }

            if (at == 0)
            {
                _ = published.DoAction(id, step.First % (1 + 1));
                _ = published.Focus(id);
                _ = published.SetCaret(id, step.First % MostElements);
            }

            at--;
        }
    }

    /// <summary>Presses, drags, scrolls and releases on an element.</summary>
    /// <param name="ui">The running tree.</param>
    /// <param name="element">The element.</param>
    /// <param name="step">The step.</param>
    private static void Point(UiWindow ui, IElement element, Step step)
    {
        var x = (int)ElementDriver.MiddleX(element) + (step.First % Kinds) - (Kinds >> 1);
        var y = (int)ElementDriver.MiddleY(element) + (step.Second % Kinds) - (Kinds >> 1);
        var button = (uint)(step.Second % Kinds == 0 ? PointerButtons.Right : PointerButtons.Left);
        _ = ElementInput.Handle(ui.Host, new(WindowEventKind.PointerDown, x, y, button, 0));
        Refusals.Allow(ui.Draw);
        _ = ElementInput.Handle(ui.Host, new(WindowEventKind.PointerMoved, x + step.First - (Choices >> 1), y + (step.Second % Kinds), button, 0));
        _ = ElementInput.Handle(ui.Host, new(WindowEventKind.PointerUp, x, y, button, 0));
        _ = ElementInput.Handle(ui.Host, new(WindowEventKind.Scrolled, x, y, unchecked((uint)((step.Kind % (1 + 1 + 1)) - 1) * (uint)WindowEvent.ScrollNotch), 0));
    }

    /// <summary>One element of a tree.</summary>
    /// <param name="Make">Makes it.</param>
    /// <param name="Parent">Chooses what holds it.</param>
    private sealed record Planned(Func<IElement> Make, int Parent);

    /// <summary>One step.</summary>
    /// <param name="Kind">What happens.</param>
    /// <param name="First">Chooses an element.</param>
    /// <param name="Second">Chooses the rest.</param>
    private sealed record Step(int Kind, int First, int Second);
}
