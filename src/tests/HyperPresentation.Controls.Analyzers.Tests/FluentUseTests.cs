// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Generator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace HyperPresentation.Controls.Analyzers.Tests;

/// <summary>Checks the C# that builds elements with their generated methods: the limits, the children, and the commands signals run.</summary>
public sealed class FluentUseTests
{
    /// <summary>An element with limits and signals, and a panel.</summary>
    private const string Elements = """
        #nullable enable
        using System;
        using System.ComponentModel.DataAnnotations;
        using HyperPresentation.Controls.Elements;

        namespace Acme;

        public sealed partial class Knob : IGenerated
        {
            [Range(0, 10)] public int Level { get; set; }
            [StringLength(4)] public string? Label { get; set; }
            public IObservable<int> Turned { get; } = null!;
            public IObservable<ReactiveUI.Primitives.RxVoid> Pressed { get; } = null!;
        }

        public partial class Frame : IGenerated, IPanel
        {
        }
        """;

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
        var reported = await Analyze($$"""using Acme; public static class Call { public static void Run() => new Knob().{{call}}; }""");

        await Assert.That(reported).IsEqualTo(expected);
    }

    /// <summary>Verifies an element added twice by the method that adds children is reported.</summary>
    /// <param name="body">The statements, with a panel and two elements to hand.</param>
    /// <param name="expected">The problem, or empty for none.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("panel.Children(first, second);", "")]
    [Arguments("panel.Children(first, first);", "HUI102")]
    [Arguments("panel.Children(panel);", "HUI102")]
    [Arguments("panel.Children(first); panel.Children(first);", "HUI102")]
    [Arguments("panel.Children(first); panel.Children(second, second);", "HUI102")]
    [Arguments("panel.Children(new Frame(), new Frame());", "")]
    [Arguments("var all = new[] { first, first }; panel.Children(all);", "")]
    [Arguments("panel.Children(new[] { first, first });", "HUI102")]
    [Arguments("panel.Children(new Knob[2]);", "")]
    [Arguments("FrameList.Children(first, first);", "")]
    public async Task ChildAddedTwice_IsReported(string body, string expected)
    {
        var reported = await Analyze($$"""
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
            """);

        await Assert.That(reported).IsEqualTo(expected);
    }

    /// <summary>Verifies a ReactiveUI command is checked against what the signal that runs it carries.</summary>
    /// <param name="call">The call on a knob.</param>
    /// <param name="expected">The problem, or empty for none.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("TurnedCommand(whole, fail, bag)", "")]
    [Arguments("TurnedCommand(real, fail, bag)", "HUI107")]
    [Arguments("TurnedCommand(reals, fail, bag)", "HUI107")]
    [Arguments("TurnedCommand(wholes, fail, bag)", "")]
    [Arguments("TurnedCommand(nothing, fail, bag)", "HUI107")]
    [Arguments("TurnedCommand(plain, fail, bag)", "")]
    [Arguments("TurnedCommand((System.Windows.Input.ICommand)null!, fail, bag)", "")]
    [Arguments("PressedCommand(nothing, fail, bag)", "")]
    [Arguments("PressedCommand(whole, fail, bag)", "HUI108")]
    [Arguments("PressedCommand(text, fail, bag)", "HUI108")]
    [Arguments("PressedCommand(maybe, fail, bag)", "")]
    [Arguments("OnTurned(static value => { }, fail, bag)", "")]
    [Arguments("BareCommand()", "")]
    [Arguments("OddCommand(real)", "")]
    [Arguments("LooseCommand(real)", "")]
    public async Task CommandOfASignal_IsChecked(string call, string expected)
    {
        var reported = await Analyze(
            $$"""
            #nullable enable
            using System;
            using System.Collections.Generic;
            using Acme;
            using ReactiveUI;
            using ReactiveUI.Primitives;

            public static class OwnFluent
            {
                public static Knob BareCommand(this Knob knob) => knob;
                public static Knob OddCommand(this Knob knob, System.Windows.Input.ICommand command) => knob;
                public static Knob OnLoose(this Knob knob, int value) => knob;
                public static Knob LooseCommand(this Knob knob, System.Windows.Input.ICommand command) => knob;
            }

            public static class Call
            {
                public static void Run(
                    ReactiveCommand<int, int> whole,
                    ReactiveCommand<double, int> real,
                    ReactiveCommand<RxVoid, int> nothing,
                    ReactiveCommand<string, int> text,
                    ReactiveCommand<string?, int> maybe,
                    IObservable<ReactiveCommand<double, int>?> reals,
                    IObservable<ReactiveCommand<int, int>?> wholes,
                    System.Windows.Input.ICommand plain,
                    Action<Exception> fail,
                    List<IDisposable> bag) => new Knob().{{call}};
            }
            """,
            ReactiveCommands.Source);

        await Assert.That(reported).IsEqualTo(expected);
    }

    /// <summary>Writes the fluent methods beside C# and runs the analyzer over all of it.</summary>
    /// <param name="sources">The C#, beside the elements.</param>
    /// <returns>The ids reported, joined by commas.</returns>
    private static async Task<string> Analyze(params string[] sources)
    {
        var compilation = GeneratorRun.Compile([Elements, .. sources]);
        _ = CSharpGeneratorDriver
            .Create([new FluentGenerator().AsSourceGenerator(), new ElementGenerator().AsSourceGenerator()], parseOptions: (CSharpParseOptions)compilation.SyntaxTrees[0].Options)
            .RunGeneratorsAndUpdateCompilation(compilation, out var output, out _);
        await Assert.That(output.GetDiagnostics().Where(static problem => problem.Severity == DiagnosticSeverity.Error)).IsEmpty();

        var reported = await output.WithAnalyzers([new ApiUsageAnalyzer()]).GetAnalyzerDiagnosticsAsync();
        return string.Join(',', reported.Select(static problem => problem.Id));
    }
}
