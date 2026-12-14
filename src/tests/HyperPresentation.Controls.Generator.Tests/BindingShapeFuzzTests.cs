// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using CsCheck;
using HyperPresentation.Testing;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>
/// Writes view models with members of any type, access and shape, hooks of any signature, and layouts that bind any of them to any
/// two-way property. The generator may report a problem but may not fail, and a project it accepts must compile.
/// </summary>
public sealed class BindingShapeFuzzTests
{
    /// <summary>The members of one view model.</summary>
    private const int Members = 4;

    /// <summary>The most elements in one layout.</summary>
    private const int MostElements = 4;

    /// <summary>The digits of a colour without its alpha.</summary>
    private const int ColorDigits = 6;

    /// <summary>The numbers a choice is made from.</summary>
    private const int Choices = 1000;

    /// <summary>The types a member, a parameter or a change has.</summary>
    private static readonly string[] Types =
    [
        "bool", "sbyte", "byte", "short", "ushort", "int", "uint", "long", "ulong", "float", "double", "decimal", "string", "object",
        "System.DateOnly?", "System.TimeOnly?", "int?", "double?", "Sample.Row", "Sample.Paper",
    ];

    /// <summary>The ways a member is declared, with its type in place of the first hole and its name in the second.</summary>
    private static readonly string[] Shapes =
    [
        "public {0} {1} {{ get; set; }}",
        "public {0} {1} {{ get; init; }}",
        "public {0} {1} {{ get; }}",
        "public {0} {1} {{ get; private set; }}",
        "public ReactiveUI.Primitives.Signals.Signal<{0}> {1} {{ get; }} = new();",
        "public System.IObservable<{0}> {1} {{ get; }} = null!;",
        "public Both<{0}, {0}> {1} {{ get; }} = null!;",
        "public Both<{0}, string> {1} {{ get; }} = null!;",
        "public Both<{0}, object> {1} {{ get; }} = null!;",
        "public System.IObserver<{0}> {1} {{ get; }} = null!;",
    ];

    /// <summary>The ways a method is declared, with its parameter's type in place of the first hole and its name in the second.</summary>
    private static readonly string[] Methods =
    [
        "public void {1}({0} value) {{ }}",
        "public static void {1}({0} value) {{ }}",
        "internal void {1}({0} value) {{ }}",
        "public void {1}<T>({0} value) {{ }}",
        "public void {1}({0} value, int other) {{ }}",
        "public void {1}() {{ }}",
        "public void {1}<T>() {{ }}",
        "public void {1}(ref {0} value) {{ }}",
        "public void {1}(in {0} value) {{ }}",
        "public static string {1}(ref {0} value) => \"\";",
        "public int {1}(string value) => 0;",
    ];

    /// <summary>The two-way properties of the elements, as layout keys.</summary>
    private static readonly string[] Properties =
    [
        "CheckBox.isChecked", "RadioButton.isChecked", "Switch.isOn", "Expander.isExpanded", "Tag.isChecked", "TextField.text", "ComboBox.selectedIndex",
        "Pager.current", "NumberBox.value", "Slider.value", "TimePicker.time", "DatePicker.date", "ColorPicker.selectedColor", "ScrollBar.position",
        "Rating.value", "RangeSlider.lower", "SplitView.position", "StepIndicator.current", "SheetView.zoom", "ItemSpinner.value",
        "Sample.Sticky.note", "Sample.Sticky.amount", "Sample.Sticky.tagged", "Column.name", "Column.contextMenu",
        "Sample.Sticky.gone", "Sample.Sticky.odd", "Sample.Sticky.shared", "Sample.Sticky.hidden", "Sample.Sticky.item",
    ];

    /// <summary>The signals of the elements, as layout keys.</summary>
    private static readonly string[] Signals = ["Button.clicked", "Slider.valueChanged", "CheckBox.checkedChanged", "TextField.textChanged", "TextField.submitted"];

    /// <summary>The hooks a view class writes.</summary>
    private static readonly string[] Hooks =
    [
        string.Empty,
        "private partial void OnBound(Model viewModel, ReactiveUI.Primitives.Disposables.MultipleDisposable bindings) { }",
        "private partial void OnBuilt(HyperPresentation.Controls.Elements.Column content) { }",
        "private partial void OnBound(IModel viewModel, ReactiveUI.Primitives.Disposables.MultipleDisposable bindings) { }",
        "internal partial void OnBound(Model viewModel, ReactiveUI.Primitives.Disposables.MultipleDisposable bindings) { }",
        "public int OnBound(Model viewModel, ReactiveUI.Primitives.Disposables.MultipleDisposable bindings) => 0;",
        "public void OnBound(int one) { }",
    ];

    /// <summary>Gets the literal values a number is written as.</summary>
    private static Gen<string> Numbers { get; } = Gen.OneOf(
        Gen.Int.Select(static value => value.ToString(System.Globalization.CultureInfo.InvariantCulture)),
        Gen.ULong.Select(static value => $"{value}{value}"),
        Gen.Double.Select(static value => value.ToString(System.Globalization.CultureInfo.InvariantCulture)),
        Gen.OneOf("1e40", "1e400", "\"1\"", "true", "null", "1", "\"same\"", "\"Same\"", "{}", "[]", "\"Act\"", "\"M0\"", "{ \"command\": \"M0\", \"parameter\": \"M1\" }"),
        Gen.String[Gen.Char["09afAF09afAF#gz"], ColorDigits - 1, ColorDigits + 1 + 1].Select(static value => $"\"#{value}\""));

    /// <summary>Gets one element: its property, the member it binds, how, and a number for its value.</summary>
    private static Gen<Bound> Elements { get; } = Gen.Select(
        Gen.Int[0, Properties.Length + Signals.Length - 1],
        Gen.Int[0, Choices],
        Gen.Frequency((FuzzCounts.Common, Gen.Const("twoWay")), (FuzzCounts.Rare, Gen.OneOf("oneWay", "oneTime"))),
        Gen.Bool,
        Numbers,
        static (property, member, mode, invert, number) => new Bound(property, member, mode, invert, number));

    /// <summary>Verifies any view model, hook and layout either generates code that compiles or draws a report.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyShapes_CompileOrAreReported()
    {
        var checkedCases = 0;
        var accepted = 0;
        await Gen.Select(
            Gen.Select(Gen.Int[0, Types.Length - 1], Gen.Int[0, Shapes.Length - 1]).Array[Members],
            Gen.Select(Gen.Int[0, Types.Length - 1], Gen.Int[0, Methods.Length - 1], Gen.Bool),
            Elements.Array[0, MostElements],
            Gen.Select(Gen.Int[0, Hooks.Length - 1], Gen.Frequency((FuzzCounts.Common, Gen.Const(-1)), (FuzzCounts.Rare, Gen.Int[0, Choices])), Gen.Char["{}[],:\"x\n"]))
            .SampleAsync(
                async (members, method, elements, rest) =>
                {
                    _ = Interlocked.Increment(ref checkedCases);
                    var model = Model(members, method);
                    var (hook, damaged, damage) = rest;
                    var view = $"namespace Sample; public partial class View {{ {Hooks[hook]} }}";
                    var layout = Layout(members, method.Item2, elements);
                    if (damaged >= 0)
                    {
                        layout = layout.Insert(damaged % layout.Length, damage.ToString());
                    }

                    var outcome = await GeneratorRun.Run(layout, model, view);
                    if (!outcome.GeneratorProblems.IsEmpty)
                    {
                        throw new InvalidOperationException(string.Join('\n', outcome.GeneratorProblems));
                    }

                    if (!outcome.Problems.IsEmpty)
                    {
                        return true;
                    }

                    _ = Interlocked.Increment(ref accepted);

                    // A hook written with another parameter type is the class's mistake, which the compiler reports on both halves.
                    var errors = outcome.Compilation.GetDiagnostics().Where(static problem =>
                        problem is { Severity: DiagnosticSeverity.Error, Id: not "CS8795" }
                        && problem.Location.SourceTree?.FilePath.Contains("Generator", StringComparison.Ordinal) == true);
                    var written = string.Join('\n', errors);
                    return written.Length == 0 ? true : throw new InvalidOperationException($"{written}\n{outcome.Generated}");
                },
                iter: FuzzCounts.Iterations * (1 + 1));

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
        await Assert.That(accepted).IsGreaterThan(0);
    }

    /// <summary>Writes the view model and the classes beside it.</summary>
    /// <param name="members">Each member's type and shape.</param>
    /// <param name="method">The method's parameter type, its shape and whether the base class declares it.</param>
    /// <returns>The source.</returns>
    private static string Model((int Type, int Shape)[] members, (int Type, int Shape, bool Inherited) method)
    {
        var declared = string.Format(System.Globalization.CultureInfo.InvariantCulture, Methods[method.Shape], Types[method.Type], "Act");
        var builder = new StringBuilder("""
            #nullable enable
            namespace Sample;

            public enum Paper : byte { A4, Letter }

            public sealed class Row
            {
                public string Name { get; } = "";
                public int Size { get; }
                public System.Collections.Generic.List<Row> Kids { get; } = new();
            }

            [HyperPresentation.Controls.Elements.GeneratedElement(HyperPresentation.Controls.Elements.ElementShape.Children)]
            public sealed partial class Sticky
            {
                public static string Shared { get; set; } = "";
                internal string Hidden { get; set; } = "";
                public string this[int index] { get => ""; set { } }
                [System.Obsolete] public string Tagged { get; set; } = "";
                [HyperPresentation.Controls.Declarative.UserChanges("Missing")] public string Gone { get; set; } = "";
                [HyperPresentation.Controls.Declarative.UserChanges("Plain")] public string Odd { get; set; } = "";
                public string Plain { get; set; } = "";
                public decimal Amount { get; set; }
                [HyperPresentation.Controls.Declarative.UserChanges("Edited")] public string Note { get; set; } = "";
                public System.IObservable<string> Edited { get; } = null!;
            }

            public sealed class Both<TOut, TIn> : System.IObservable<TOut>, System.IObserver<TIn>
            {
                public System.IDisposable Subscribe(System.IObserver<TOut> observer) => null!;
                public void OnNext(TIn value) { }
                public void OnError(System.Exception error) { }
                public void OnCompleted() { }
            }

            """)
            .Append("public class Base { ").Append(method.Inherited ? declared : string.Empty).AppendLine(" }")
            .AppendLine("public interface IBase { string FromFace => \"\"; } public interface IModel : IBase { }")
            .AppendLine("public sealed class Model : Base, IModel {")
            .AppendLine("public System.Collections.Generic.List<Row> Items { get; } = new();")
            .AppendLine(method.Inherited ? string.Empty : declared);
        for (var index = 0; index < members.Length; index++)
        {
            _ = builder.AppendFormat(System.Globalization.CultureInfo.InvariantCulture, Shapes[members[index].Shape], Types[members[index].Type], $"M{index}").AppendLine();
        }

        return builder.AppendLine("}").ToString();
    }

    /// <summary>Writes a layout binding each element's property to a member, with a list that activates the method.</summary>
    /// <param name="members">Each member's type and shape.</param>
    /// <param name="method">The method's shape.</param>
    /// <param name="elements">The elements.</param>
    /// <returns>The layout.</returns>
    private static string Layout((int Type, int Shape)[] members, int method, Bound[] elements)
    {
        var children = new List<string>(elements.Length + 1);
        foreach (var element in elements)
        {
            children.Add(Element(members.Length, element));
        }

        var list = method % (1 + 1 + 1);
        if (list == 0)
        {
            children.Add("""{ "type": "ListView", "itemList": { "bind": "Items", "activated": "Act" } }""");
        }
        else if (list == 1)
        {
            var kids = method % (1 + 1) == 0 ? "Kids" : $"M{method % members.Length}";
            children.Add($$"""{ "type": "TreeView", "itemTree": { "bind": "Items", "text": "Name", "children": "{{kids}}" } }""");
        }
        else
        {
            children.Add($$"""{ "type": "Column", "itemViews": { "bind": "Items", "selected": "M{{method % members.Length}}" } }""");
            children.Add("""{ "type": "ListView", "itemList": { "bind": "Items", "text": "Sample.Model.Act" } }""");
        }

        return $$"""
            {
              "class": "Sample.View",
              "viewModel": "Sample.Model",
              "root": {
                "type": "Column",
                "children": [
                  {{string.Join(",\n", children)}}
                ]
              }
            }
            """;
    }

    /// <summary>Writes one element, binding a member to its property or signal.</summary>
    /// <param name="members">The number of members.</param>
    /// <param name="element">The element.</param>
    /// <returns>The element's JSON.</returns>
    private static string Element(int members, Bound element)
    {
        var property = element.Property < Properties.Length ? Properties[element.Property] : Signals[element.Property - Properties.Length];
        var dot = property.LastIndexOf('.', StringComparison.Ordinal);
        var (type, key) = (property[..dot], property[(dot + 1)..]);

        // The numbers past the last member name the interface member, or write a literal or a method name instead of a binding.
        var member = element.Member % (members + 1 + 1);
        var name = member == members ? "FromFace" : $"M{member}";
        var signal = Signals.Contains(property);
        if (member > members || (signal && element.Invert))
        {
            return $$"""{ "type": "{{type}}", "{{key}}": {{element.Number}} }""";
        }

        var value = signal ? $"\"{name}\"" : $$"""{ "bind": "{{name}}", "mode": "{{element.Mode}}"{{(element.Invert ? ", \"invert\": true" : string.Empty)}} }""";
        return $$"""{ "type": "{{type}}", "{{key}}": {{value}} }""";
    }

    /// <summary>One element of a layout.</summary>
    /// <param name="Property">Which property it sets.</param>
    /// <param name="Member">Which member it binds.</param>
    /// <param name="Mode">The binding's mode.</param>
    /// <param name="Invert">Whether a bool is turned over.</param>
    /// <param name="Number">The literal written when it binds no member.</param>
    private sealed record Bound(int Property, int Member, string Mode, bool Invert, string Number);
}
