// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>
/// A generated pass over every public element: random values on every public property it can generate, then random input
/// through a real window, drawn on the CPU backend.
/// </summary>
public sealed class ElementFuzzTests
{
    /// <summary>The fuzzed window's width.</summary>
    private const int Width = 320;

    /// <summary>The fuzzed window's height.</summary>
    private const int Height = 240;

    /// <summary>The most property assignments in one case.</summary>
    private const int MostAssignments = 10;

    /// <summary>The most window events in one case.</summary>
    private const int MostEvents = 30;

    /// <summary>The most children added to a panel.</summary>
    private const int MostChildren = 3;

    /// <summary>The number of events handled between frames.</summary>
    private const int EventsPerFrame = 4;

    /// <summary>How far outside the window a pointer event may land.</summary>
    private const int Margin = 10;

    /// <summary>The largest ordinary event code, past the last key.</summary>
    private const int CodeLimit = 600;

    /// <summary>The parts of a notch a scroll amount is measured in.</summary>
    private const int NotchParts = 60;

    /// <summary>What a screen reader asks.</summary>
    private enum ReaderAsk
    {
        /// <summary>Reads a node.</summary>
        Get = 0,

        /// <summary>Finds the node at a point.</summary>
        HitTest = 1,

        /// <summary>Runs one of a node's actions.</summary>
        DoAction = 2,

        /// <summary>Moves focus to a node.</summary>
        Focus = 3,

        /// <summary>Moves a node's caret.</summary>
        SetCaret = 4,
    }

    /// <summary>Gets every public element type with a public parameterless constructor.</summary>
    private static Type[] ElementTypes { get; } = [.. typeof(Element).Assembly.GetExportedTypes()
        .Where(static type => type.IsSubclassOf(typeof(Element)) && !type.IsAbstract && type.GetConstructor(Type.EmptyTypes) is not null)
        .OrderBy(static type => type.FullName, StringComparer.Ordinal)];

    /// <summary>Gets the property types left out on purpose: services and backends the host or app supplies, which tests cover with doubles.</summary>
    private static HashSet<Type> Unfuzzable { get; } =
    [
        typeof(ICanvasContent),
        typeof(ITextClipboard),
        typeof(IToolIcon),
        typeof(Sheets.ISheetSource),
        typeof(Sheets.ISheetOverlay),
        typeof(Sheets.SheetRenderer),
        typeof(Sheets.RenderClient),
        typeof(TimeProvider),
        typeof(CancellationToken),
        typeof(IReadOnlyList<Tile>),
        typeof(TabPage),
    ];

    /// <summary>Gets window input of every kind, mostly inside the window.</summary>
    private static Gen<WindowEvent> Events { get; } = Gen.Select(
        Gen.OneOf(
            WindowEventKind.KeyDown,
            WindowEventKind.KeyUp,
            WindowEventKind.PointerDown,
            WindowEventKind.PointerUp,
            WindowEventKind.PointerMoved,
            WindowEventKind.Scrolled,
            WindowEventKind.TextInput,
            WindowEventKind.PointerLeft,
            WindowEventKind.None),
        Gen.Int[-Margin, Width + Margin],
        Gen.Int[-Margin, Height + Margin],
        Gen.Frequency((FuzzInputs.Common, Gen.Int[0, CodeLimit].Select(static code => (uint)code)), (FuzzInputs.Rare, Gen.UInt)),
        FuzzInputs.Modifiers,
        static (kind, x, y, code, held) => new WindowEvent(kind, x, y, kind == WindowEventKind.Scrolled ? Scroll(code) : code, (uint)held));

    /// <summary>Gets what a screen reader asks of the published tree.</summary>
    private static Gen<ReaderStep> ReaderSteps { get; } = Gen.Select(Gen.Enum<ReaderAsk>(), Gen.Int[0, CodeLimit], PropertyValues.Int, static (ask, pick, number) => new ReaderStep(ask, pick, number));

    /// <summary>Gets one random case.</summary>
    private static Gen<ElementCase> Cases { get; } = Gen.OneOf(ElementTypes).SelectMany(static type => Gen.Select(
        Assignments(type).Array[0, MostAssignments],
        Gen.OneOf(ElementTypes).Array[0, MostChildren],
        Events.Array[0, MostEvents],
        ReaderSteps.Array[0, MostEvents],
        (assignments, children, events, reader) => new ElementCase(type, assignments, children, events, reader)));

    /// <summary>Gets every public element type, one test case each.</summary>
    /// <returns>The element types.</returns>
    public static IEnumerable<Type> EveryElementType() => ElementTypes;

    /// <summary>Verifies that any public element with any property values handles any input and draws without failing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AnyElement_WithAnyValues_HandlesInputAndDraws()
    {
        Cases.Sample(Run, iter: FuzzInputs.CostlyIterations, threads: 1);

        await Assert.That(ElementTypes.Length).IsGreaterThan(MostEvents);
    }

    /// <summary>Verifies that every element type's property types are known to the generator, so no public property is left unfuzzed by accident.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EveryWritableProperty_HasAGenerator()
    {
        var missing = ElementTypes
            .SelectMany(static type => type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            .Where(static property => property.SetMethod is { IsPublic: true } && PropertyValues.For(property.PropertyType) is null)
            .Select(static property => property.PropertyType)
            .Distinct()
            .Where(static type => !Unfuzzable.Contains(type))
            .Select(static type => type.FullName)
            .ToArray();

        await Assert.That(missing).IsEmpty();
    }

    /// <summary>Verifies that an element takes every edge value of every public property, drawing after each, then handles a script of every kind of input.</summary>
    /// <param name="type">The element type.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [MethodDataSource(nameof(EveryElementType))]
    public async Task EveryProperty_TakesEveryEdgeValue(Type type)
    {
        using var window = new FakeWindow(Width, Height);
        var element = (Element)Activator.CreateInstance(type)!;
        var root = new Column();
        root.Add(element);
        if (element is Panel panel)
        {
            panel.Add(new Label { Text = "child" });
        }

        using var ui = UiWindow.Attach(window, root, new("Edges", 0, 0));
        var sets = 0;
        foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance).OrderBy(static property => property.Name, StringComparer.Ordinal))
        {
            if (property.SetMethod is not { IsPublic: true } || PropertyValues.For(property.PropertyType) is null)
            {
                continue;
            }

            var original = property.GetValue(element);
            foreach (var value in PropertyValues.Edges(property.PropertyType))
            {
                Refuse(() => property.SetValue(element, value));
                ui.Draw();
                sets++;
            }

            Refuse(() => property.SetValue(element, original));
        }

        ui.Draw();
        foreach (var input in Script(element))
        {
            _ = ElementInput.Handle(ui.Host, input);
            ui.Draw();
        }

        await Assert.That(sets).IsGreaterThanOrEqualTo(0);
    }

    /// <summary>
    /// Verifies that every non-nullable text or list property of every element turns null into an empty value, as callers without
    /// nullable annotations, such as generated layouts or reflection, can pass null.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NullForANonNullableProperty_ReadsBackEmpty()
    {
        var nullability = new NullabilityInfoContext();
        var kept = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var type in ElementTypes)
        {
            foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (property.SetMethod is not { IsPublic: true } || property.PropertyType.IsValueType || (property.PropertyType.IsInterface && !property.PropertyType.IsGenericType)
                    || nullability.Create(property).WriteState == NullabilityState.Nullable)
                {
                    continue;
                }

                var element = (Element)Activator.CreateInstance(type)!;
                property.SetValue(element, null);
                if (property.GetValue(element) is null)
                {
                    _ = kept.Add($"{property.DeclaringType!.Name}.{property.Name}");
                }
            }
        }

        await Assert.That(kept).IsEmpty();
    }

    /// <summary>Makes a script of every kind of input aimed at an element: presses, drags, scrolls, every navigation key and typing.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The events.</returns>
    private static IEnumerable<WindowEvent> Script(Element element)
    {
        var x = (int)ElementDriver.MiddleX(element);
        var y = (int)ElementDriver.MiddleY(element);
        const uint left = (uint)Core.Input.PointerButtons.Left;
        yield return new(WindowEventKind.PointerMoved, x, y, 0, 0);
        yield return new(WindowEventKind.PointerDown, x, y, left, 0);
        yield return new(WindowEventKind.PointerMoved, x + Margin, y + Margin, left, 0);
        yield return new(WindowEventKind.PointerUp, x + Margin, y + Margin, left, 0);
        yield return new(WindowEventKind.PointerDown, x, y, (uint)Core.Input.PointerButtons.Right, 0);
        yield return new(WindowEventKind.PointerUp, x, y, (uint)Core.Input.PointerButtons.Right, 0);
        yield return new(WindowEventKind.Scrolled, x, y, unchecked((uint)-WindowEvent.ScrollNotch), 0);
        yield return new(WindowEventKind.Scrolled, x, y, (uint)WindowEvent.ScrollNotch, (uint)Core.Input.KeyModifiers.Shift);
        foreach (var key in Enum.GetValues<Core.Input.Key>())
        {
            yield return new(WindowEventKind.KeyDown, x, y, (uint)key, 0);
            yield return new(WindowEventKind.KeyDown, x, y, (uint)key, (uint)(Core.Input.KeyModifiers.Shift | Core.Input.KeyModifiers.Control));
            yield return new(WindowEventKind.KeyUp, x, y, (uint)key, 0);
        }

        yield return new(WindowEventKind.TextInput, x, y, 'a', 0);
        yield return new(WindowEventKind.PointerLeft, -1, -1, 0, 0);
    }

    /// <summary>Turns a generated code into a scroll amount of up to five notches either way, including parts of a notch.</summary>
    /// <param name="code">The generated code.</param>
    /// <returns>The scroll amount as the event carries it.</returns>
    private static uint Scroll(uint code) => unchecked((uint)((((int)(code % CodeLimit)) - (CodeLimit >> 1)) * WindowEvent.ScrollNotch / NotchParts));

    /// <summary>Makes assignments for one type's writable properties.</summary>
    /// <param name="type">The element type.</param>
    /// <returns>The generator, or one that yields nothing to assign when the type has no generated properties.</returns>
    private static Gen<Assignment> Assignments(Type type)
    {
        var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(static property => property.SetMethod is { IsPublic: true } && PropertyValues.For(property.PropertyType) is not null)
            .OrderBy(static property => property.Name, StringComparer.Ordinal)
            .ToArray();
        return properties.Length == 0 ? Gen.Const(new Assignment(null, null, false)) : Gen.OneOf(properties).SelectMany(static property => Gen.Select(
            PropertyValues.For(property.PropertyType)!,
            Gen.Bool,
            (value, late) => new Assignment(property, value, late)));
    }

    /// <summary>Runs one case and throws when anything but a documented refusal escapes.</summary>
    /// <param name="fuzz">The case.</param>
    private static void Run(ElementCase fuzz)
    {
        using var window = new FakeWindow(Width, Height);
        var element = (Element)Activator.CreateInstance(fuzz.Type)!;
        var root = new Column();
        root.Add(element);
        if (element is Panel panel)
        {
            foreach (var child in fuzz.Children)
            {
                Refuse(() => panel.Add((Element)Activator.CreateInstance(child)!));
            }
        }

        Assign(element, fuzz.Assignments, false);
        using var ui = UiWindow.Attach(window, root, new("Fuzz", 0, 0));
        ui.Draw();
        Assign(element, fuzz.Assignments, true);
        for (var index = 0; index < fuzz.Events.Length; index++)
        {
            _ = ElementInput.Handle(ui.Host, fuzz.Events[index]);
            if (index % EventsPerFrame == 0)
            {
                ui.Draw();
            }
        }

        ui.Pump(0);
        ui.Draw();
        Read(window.Tree!, fuzz.Reader);
        ui.Draw();
    }

    /// <summary>Asks the published tree what a screen reader would, on nodes that exist and on ids that do not.</summary>
    /// <param name="tree">The published tree.</param>
    /// <param name="steps">The questions.</param>
    private static void Read(Core.Accessibility.IAccessibleTree tree, ReaderStep[] steps)
    {
        var ids = new List<int>();
        Collect(tree, tree.RootId, ids);
        foreach (var step in steps)
        {
            // Most questions name a real node; the rest use any number, as a stale or confused reader might.
            var id = step.Pick % (ids.Count + 1) < ids.Count ? ids[step.Pick % (ids.Count + 1)] : step.Number;
            _ = step.Ask switch
            {
                ReaderAsk.Get => tree.Get(id) is not null,
                ReaderAsk.HitTest => tree.HitTest(step.Pick % Width, step.Number % Height) >= 0,
                ReaderAsk.DoAction => tree.DoAction(id, step.Number),
                ReaderAsk.Focus => tree.Focus(id),
                _ => tree.SetCaret(id, step.Number),
            };
        }
    }

    /// <summary>Collects every node id under a node.</summary>
    /// <param name="tree">The tree.</param>
    /// <param name="id">The node to start from.</param>
    /// <param name="ids">The ids found so far.</param>
    private static void Collect(Core.Accessibility.IAccessibleTree tree, int id, List<int> ids)
    {
        if (tree.Get(id) is not { } node)
        {
            return;
        }

        ids.Add(id);
        foreach (var child in node.Children)
        {
            Collect(tree, child, ids);
        }
    }

    /// <summary>Sets the assignments made before or after the element joins the window.</summary>
    /// <param name="element">The element.</param>
    /// <param name="assignments">The assignments.</param>
    /// <param name="late">Whether to set the late ones.</param>
    private static void Assign(Element element, Assignment[] assignments, bool late)
    {
        foreach (var assignment in assignments)
        {
            if (assignment.Property is { } property && assignment.Late == late)
            {
                Refuse(() => property.SetValue(element, assignment.Value));
            }
        }
    }

    /// <summary>Runs an action that may refuse bad input with an argument or state exception, and lets anything else escape.</summary>
    /// <param name="action">The action.</param>
    private static void Refuse(Action action)
    {
        try
        {
            action();
        }
        catch (TargetInvocationException exception) when (exception.InnerException is ArgumentException or InvalidOperationException)
        {
            // A setter refused a value outside its contract.
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            // A panel refused a child it cannot hold.
        }
    }

    /// <summary>One property value to set.</summary>
    /// <param name="Property">The property, or null for none.</param>
    /// <param name="Value">The value.</param>
    /// <param name="Late">Whether it is set after the element joins the window.</param>
    private sealed record Assignment(PropertyInfo? Property, object? Value, bool Late)
    {
        /// <inheritdoc/>
        public override string ToString() => $"{Property?.Name} = {Value ?? "null"}{(Late ? " (late)" : string.Empty)}";
    }

    /// <summary>One fuzz case.</summary>
    /// <param name="Type">The element type.</param>
    /// <param name="Assignments">The property values.</param>
    /// <param name="Children">The children added when the element is a panel.</param>
    /// <param name="Events">The window input.</param>
    /// <param name="Reader">The screen reader's questions after the input.</param>
    private sealed record ElementCase(Type Type, Assignment[] Assignments, Type[] Children, WindowEvent[] Events, ReaderStep[] Reader)
    {
        /// <inheritdoc/>
        public override string ToString() =>
            $"{Type.Name} [{string.Join("; ", Assignments.Select(static a => a.ToString()))}] children [{string.Join(", ", Children.Select(static c => c.Name))}] "
            + $"events [{string.Join(", ", Events)}] reader [{string.Join(", ", Reader)}]";
    }

    /// <summary>One screen reader question.</summary>
    /// <param name="Ask">What is asked.</param>
    /// <param name="Pick">Picks a known node, or a point's x.</param>
    /// <param name="Number">An id, action, caret offset or point's y.</param>
    private sealed record ReaderStep(ReaderAsk Ask, int Pick, int Number);
}
