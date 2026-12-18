// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using CsCheck;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks the fluent methods written for elements: which members get them, and that code using them compiles.</summary>
public sealed class FluentGeneratorTests
{
    /// <summary>The number of generated elements read.</summary>
    private const int FuzzIterations = 40;

    /// <summary>What the name of a file of fluent methods holds.</summary>
    private const string FluentFiles = "Fluent";

    /// <summary>Elements with every kind of member, an element interface, and types that take no methods.</summary>
    private const string Elements = """
        #nullable enable
        using System.ComponentModel;
        using System.ComponentModel.DataAnnotations;
        using HyperPresentation.Controls.Elements;

        namespace Acme;

        public interface IMarked : IElement
        {
            int Mark { get; set; }
        }

        public sealed partial class Knob : IGenerated, IMarked
        {
            private readonly System.IObservable<int> _turned = null!;
            private readonly System.IObservable<string> _labelChanged = null!;

            public int Mark { get; set; }

            [Range(0, 10)]
            public int Level { get; set; }

            [Range(0.0, double.PositiveInfinity)]
            public double Travel { get; set; }

            [Range(double.NegativeInfinity, 0.0, MinimumIsExclusive = true)]
            public double Depth { get; set; }

            [StringLength(8, MinimumLength = 1)]
            [Localizable(true)]
            public string Label { get; set; } = "";

            [AllowedValues("a", "b")]
            public string Choice { get; set; } = "a";

            [RegularExpression("[a-z]+")]
            public string? Code { get; set; }

            public System.Func<int, string>? Format { get; set; }

            public System.IObservable<int> Turned => _turned;

            public System.IObservable<string> LabelChanged => _labelChanged;

            public System.IObservable<int> LevelChanged => null!;

            public System.IObservable<string> CodeChanged => null!;

            public int ReadOnly => 0;

            public int Once { get; init; }

            public int Hidden { get; private set; }

            public static int Shared { get; set; }

            public int this[int index] { get => index; set { } }

            [System.Obsolete]
            public int Old { get; set; }
        }

        public partial class Frame : IGenerated, IPanel
        {
        }

        public sealed partial class Sealed : IGenerated, IPanel, IComposedControl
        {
        }

        internal interface ISecret : IElement
        {
            int Value { get; set; }
        }

        public sealed partial class Bare : IGenerated
        {
        }

        public interface IOf<T> : IElement
        {
            T? Value { get; set; }
        }

        public static class Outer
        {
            public interface IInner : IElement
            {
                int Value { get; set; }
            }
        }

        public struct Value : System.IDisposable
        {
            public void Dispose() { }
        }

        public sealed class Unrelated : System.IDisposable
        {
            public int Value { get; set; }
            public void Dispose() { }
        }
        """;

    /// <summary>Code that builds with every kind of method.</summary>
    private const string Use = """
        #nullable enable
        using System;
        using System.Collections.Generic;
        using Acme;
        using HyperPresentation.Controls.Elements;

        public static class Use
        {
            public static Frame Build(IObservable<int> levels, IObservable<string?> codes, System.Windows.Input.ICommand command, List<IDisposable> bag)
            {
                Action<Exception> fail = static error => throw error;
                var knob = new Knob()
                    .Mark(1)
                    .Level(3)
                    .Label("ok")
                    .WithFormat(static value => value.ToString())
                    .BindLevel(levels, fail, bag)
                    .BindLevel(levels, static value => { }, fail, bag)
                    .OnTurned(static value => { }, fail, bag)
                    .TurnedCommand(ReactiveUI.Primitives.Signals.Signal.Return<System.Windows.Input.ICommand?>(command), fail, bag)
                    .TurnedCommand(command, fail, bag);
                return new Frame().Children(knob, new Frame().Children());
            }
        }
        """;

    /// <summary>A control a layout declares, with a part for children.</summary>
    private const string Control = """
        { "class": "Acme.Card", "control": { "properties": { "title": "string" }, "signals": { "opened": {} }, "content": "body" },
          "root": { "type": "Column", "children": [ { "type": "Column", "name": "body" } ] } }
        """;

    /// <summary>Verifies the methods compile beside code that chains them, without a nullable warning.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Elements_GetMethodsThatCompile()
    {
        var output = Run([], Elements, Use);

        await Assert.That(Problems(output)).IsEmpty();
    }

    /// <summary>Verifies which members and types get methods and which get none.</summary>
    /// <param name="text">What the methods hold.</param>
    /// <param name="written">Whether they are written.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("class KnobFluent", true)]
    [Arguments("class MarkedInterfaceFluent", true)]
    [Arguments("class SecretInterfaceFluent", true)]
    [Arguments("internal static class SecretInterfaceFluent", true)]
    [Arguments("class FrameFluent", false)]
    [Arguments("class SealedFluent", true)]
    [Arguments("is made of its own parts", true)]
    [Arguments("class MarkedFluent", false)]
    [Arguments("class BareFluent", false)]
    [Arguments("class OfInterfaceFluent", false)]
    [Arguments("class InnerInterfaceFluent", false)]
    [Arguments("class UnrelatedFluent", false)]
    [Arguments("element.Once =", false)]
    [Arguments("element.Hidden =", false)]
    [Arguments("element.ReadOnly =", false)]
    [Arguments("element.Shared =", false)]
    [Arguments("element.Old =", false)]
    [Arguments("Knob Mark(", false)]
    [Arguments("double.PositiveInfinity", true)]
    [Arguments("double.NegativeInfinity", true)]
    [Arguments("MinimumIsExclusive = true", true)]
    public async Task Members_GetMethodsByTheirKind(string text, bool written)
    {
        var all = string.Join('\n', Run([], Elements).SyntaxTrees.Where(static tree => tree.FilePath.Contains(FluentFiles, StringComparison.Ordinal)));

        await Assert.That(all.Contains(text, StringComparison.Ordinal)).IsEqualTo(written);
    }

    /// <summary>Verifies an interface of elements gets methods on a type parameter.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ElementInterface_GetsGenericMethods()
    {
        var all = string.Join('\n', Run([], Elements).SyntaxTrees);

        await Assert.That(all).Contains("static class MarkedInterfaceFluent");
        await Assert.That(all).Contains("static TElement Mark<TElement>(this TElement element, int value)");
    }

    /// <summary>Verifies a control a layout declares gets methods, its children going to its part.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DeclaredControl_GetsMethods()
    {
        var output = Run([new LayoutText("/project/Card.ui.json", Control), new LayoutText("/project/Again.ui.json", Control)], Elements);
        var all = string.Join('\n', output.SyntaxTrees);

        await Assert.That(all).Contains("static class CardFluent");
        await Assert.That(all).Contains("element.Body.Add(child);");
        await Assert.That(output.SyntaxTrees.Count(static tree => tree.FilePath.EndsWith("Acme.Card.Fluent.g.cs", StringComparison.Ordinal))).IsEqualTo(1);
    }

    /// <summary>Verifies a layout that declares no control, or one with no class, adds no methods.</summary>
    /// <param name="layout">The layout.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("""{ "class": "Acme.View", "root": { "type": "Column" } }""")]
    [Arguments("""{ "class": "Plain", "control": {}, "root": { "type": "Column" } }""")]
    public async Task LayoutWithNoControl_AddsNothing(string layout)
    {
        var output = Run([new LayoutText("/project/View.ui.json", layout)]);

        await Assert.That(output.SyntaxTrees.Any(static tree => tree.FilePath.Contains(FluentFiles, StringComparison.Ordinal))).IsFalse();
    }

    /// <summary>Verifies a constant given to a method is checked against its property's limits.</summary>
    /// <param name="call">The call on a knob.</param>
    /// <param name="expected">The problem, or empty for none.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("Level(11)", "HUI101")]
    [Arguments("Level(10)", "")]
    [Arguments("Label(\"far too long\")", "HUI101")]
    public async Task ConstantOutsideTheLimits_IsReported(string call, string expected)
    {
        var code = $$"""using Acme; public static class Call { public static void Run() => new Knob().{{call}}; }""";

        var output = Run([], Elements, code);
        var reported = await output.WithAnalyzers([new ApiUsageAnalyzer()]).GetAnalyzerDiagnosticsAsync();

        await Assert.That(string.Join(',', reported.Select(static problem => problem.Id))).IsEqualTo(expected);
    }

    /// <summary>Verifies an element added twice by the method that adds children is reported.</summary>
    /// <param name="body">The statements, with a panel and two elements to hand.</param>
    /// <param name="expected">The number of places reported.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("panel.Children(first, second);", 0)]
    [Arguments("panel.Children(first, first);", 1)]
    [Arguments("panel.Children(panel);", 1)]
    [Arguments("panel.Children(first); panel.Children(first);", 1)]
    [Arguments("panel.Children(first); panel.Children(second, second);", 1)]
    [Arguments("panel.Children(new Frame(), new Frame());", 0)]
    [Arguments("var all = new[] { first, first }; panel.Children(all);", 0)]
    [Arguments("panel.Children(new[] { first, first });", 1)]
    [Arguments("panel.Children(new Knob[2]);", 0)]
    [Arguments("FrameList.Children(first, first);", 0)]
    public async Task ChildAddedTwice_IsReported(string body, int expected)
    {
        var code = $$"""
            using Acme;
            using HyperPresentation.Controls.Elements;

            public static class FrameList
            {
                public static void Children(params Knob[] items) { }

                public static void Run(Frame panel, Knob first, Knob second)
                {
                    {{body}}
                }
            }
            """;

        var reported = await Run([], Elements, code).WithAnalyzers([new ApiUsageAnalyzer()]).GetAnalyzerDiagnosticsAsync();

        await Assert.That(reported.Length).IsEqualTo(expected);
    }

    /// <summary>Verifies elements with any mix of properties get methods that compile.</summary>
    [Test]
    public void AnyProperties_GiveMethodsThatCompile()
    {
        var type = Gen.OneOf("int", "string", "string?", "double?", "int[]", "System.Func<int>", "System.IObservable<int>", "System.IObservable<string?>", "object");
        var accessors = Gen.OneOf("{ get; set; }", "{ get; init; }", "{ get; }");
        Gen.Select(type, accessors).Array[1, 6].Sample(
            static properties =>
            {
                var members = string.Concat(properties.Select(static (property, index) =>
                    $"public {property.Item1} P{index} {property.Item2} = default!;\n"));
                var code = $"#nullable enable\npublic sealed partial class Any : HyperPresentation.Controls.Elements.IGenerated {{ {members} }}";
                return !Problems(Run([], code)).Any();
            },
            iter: FuzzIterations);
    }

    /// <summary>Verifies the panel interface gets the method that adds children to any panel.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PanelInterface_GetsChildren()
    {
        const string Code = """
            namespace HyperPresentation.Controls.Elements
            {
                public interface IElement : System.IDisposable { }
                public interface IPanel : IElement { void Add(IElement child); }
            }
            """;
        var driver = CSharpGeneratorDriver.Create([new FluentGenerator().AsSourceGenerator()], [], new(LanguageVersion.Preview), new ProjectProperties([]));

        _ = driver.RunGeneratorsAndUpdateCompilation(GeneratorRun.CompileWithoutHyperPresentation(Code), out var output, out _);

        await Assert.That(string.Join('\n', output.SyntaxTrees)).Contains("static TElement Children<TElement>(this TElement element,");
    }

    /// <summary>Verifies a layout that cannot be read adds no methods.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnreadableLayout_AddsNothing()
    {
        var output = Run([new UnreadableText("/project/Lost.ui.json")]);

        await Assert.That(output.SyntaxTrees.Any(static tree => tree.FilePath.Contains(FluentFiles, StringComparison.Ordinal))).IsFalse();
    }

    /// <summary>Runs the fluent, element and layout generators.</summary>
    /// <param name="files">The layouts.</param>
    /// <param name="sources">The C# files.</param>
    /// <returns>The compilation with what was written.</returns>
    private static CSharpCompilation Run(ImmutableArray<AdditionalText> files, params string[] sources)
    {
        var driver = CSharpGeneratorDriver.Create(
            [new FluentGenerator().AsSourceGenerator(), new ElementGenerator().AsSourceGenerator(), new LayoutGenerator().AsSourceGenerator()],
            files,
            new(LanguageVersion.Preview),
            new ProjectProperties([]));
        var compilation = GeneratorRun.Compile(sources);
        _ = driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out _);
        return (CSharpCompilation)output;
    }

    /// <summary>Gets the errors and nullable warnings of a compilation.</summary>
    /// <param name="compilation">The compilation.</param>
    /// <returns>Each problem.</returns>
    private static IEnumerable<string> Problems(Compilation compilation) =>
        compilation.GetDiagnostics()
            .Where(static problem => problem.Severity == DiagnosticSeverity.Error || problem.Id.StartsWith("CS86", StringComparison.Ordinal))
            .Select(static problem => problem.ToString());
}
