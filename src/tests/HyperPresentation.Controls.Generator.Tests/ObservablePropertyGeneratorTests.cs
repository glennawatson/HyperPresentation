// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks the observables written for a class that declares them as partial properties.</summary>
public sealed class ObservablePropertyGeneratorTests
{
    /// <summary>The step whose results the build caches.</summary>
    private const string Step = "ObservableProperties";

    /// <summary>Classes that declare observables: nested and generic, in two parts, and with nothing around them.</summary>
    private const string Source = """
        using System;
        using System.Collections.Generic;

        namespace Sample
        {
            public sealed partial class Door : IDisposable
            {
                public partial IObservable<string?> Opened { get; }

                internal partial IObservable<List<int>> Counted { get; }

                public void Open(string? by) => _opened.OnNext(by);

                public void Dispose() => CompleteObservables();
            }

            public sealed partial class Door
            {
                public partial IObservable<bool> Locked { get; }
            }

            public static partial class House
            {
                public sealed partial class Room<T>
                {
                    public partial IObservable<T> Entered { get; }

                    public void Leave() => CompleteObservables();
                }
            }
        }
        """;

    /// <summary>Verifies each observable is written once, in the class that declares it, and the whole compiles without a warning.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DeclaredObservables_AreWritten()
    {
        var driver = Run(Source, out var compilation);
        var files = driver.GetRunResult().GeneratedTrees;
        var text = string.Join('\n', files.Select(static tree => tree.ToString()));

        await Assert.That(compilation.GetDiagnostics().Where(static problem => problem.Severity >= DiagnosticSeverity.Warning).Select(static problem => problem.ToString())).IsEmpty();
        await Assert.That(files.Length).IsEqualTo(1 + 1);
        await Assert.That(text).Contains("public partial global::System.IObservable<string?> Opened => _opened;");
        await Assert.That(text).Contains("internal partial global::System.IObservable<global::System.Collections.Generic.List<int>> Counted => _counted;");
        await Assert.That(text).Contains("public partial global::System.IObservable<bool> Locked => _locked;");
        await Assert.That(text).Contains("partial class Room<T>");
        await Assert.That(text.Split("void CompleteObservables()").Length - 1).IsEqualTo(1 + 1);
    }

    /// <summary>Verifies a class in no namespace is written.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ClassInNoNamespace_IsWritten()
    {
        var driver = Run("public sealed partial class Bell { public partial System.IObservable<int> Rang { get; } public void End() => CompleteObservables(); }", out var compilation);

        await Assert.That(compilation.GetDiagnostics().Where(static problem => problem.Severity >= DiagnosticSeverity.Warning)).IsEmpty();
        await Assert.That(driver.GetRunResult().GeneratedTrees[0].ToString()).DoesNotContain("namespace");
    }

    /// <summary>Verifies any other property is left to whoever declares it.</summary>
    /// <param name="member">The property.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("public System.IObservable<int> Rang { get; } = null!;")]
    [Arguments("public partial System.IObservable<int> Rang { get; set; }")]
    [Arguments("public static partial System.IObservable<int> Rang { get; }")]
    [Arguments("public partial int Rang { get; }")]
    [Arguments("public partial System.IObservable<int> Rang { get; } public partial System.IObservable<int> Rang => null!;")]
    [Arguments("public partial Other.IObservable<int> Rang { get; }")]
    public async Task OtherProperty_IsLeftAlone(string member)
    {
        var driver = Run($"public partial class Bell {{ {member} }} namespace Other {{ public interface IObservable<T>; }}", out _);

        await Assert.That(driver.GetRunResult().GeneratedTrees).IsEmpty();
    }

    /// <summary>Verifies an edit elsewhere writes nothing again, and one more observable does.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnrelatedEdit_WritesNothingAgain()
    {
        var compilation = GeneratorRun.Compile(Source);
        var options = (CSharpParseOptions)compilation.SyntaxTrees[0].Options;
        var driver = Driver(options).RunGenerators(compilation);

        var wider = compilation.AddSyntaxTrees(CSharpSyntaxTree.ParseText("public sealed class Unrelated;", options));
        driver = driver.RunGenerators(wider);
        var unrelated = Reasons(driver);
        var another = Source.Replace("IObservable<bool> Locked { get; }", "IObservable<bool> Locked { get; } public partial IObservable<int> Knocked { get; }", StringComparison.Ordinal);
        var edited = CSharpSyntaxTree.ParseText(another, options);
        driver = driver.RunGenerators(wider.ReplaceSyntaxTree(wider.SyntaxTrees[0], edited));

        await Assert.That(Array.TrueForAll(unrelated, static reason => reason is IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged)).IsTrue();
        await Assert.That(Reasons(driver).Count(static reason => reason == IncrementalStepRunReason.Modified)).IsEqualTo(1);
    }

    /// <summary>Verifies an element that declares observables completes them as it is disposed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Element_CompletesItsObservablesWhenDisposed()
    {
        const string Dial = """
            using System;
            using HyperPresentation.Controls.Elements;

            namespace Sample;

            /// <summary>A dial.</summary>
            public sealed partial class Dial : IGenerated
            {
                /// <summary>Gets each turn.</summary>
                public partial IObservable<double> Turned { get; }

                /// <summary>Turns the dial.</summary>
                public void Turn(double by) => _turned.OnNext(by);
            }
            """;
        var compilation = GeneratorRun.Compile(Dial);
        var driver = CSharpGeneratorDriver
            .Create([new ElementGenerator().AsSourceGenerator(), new ObservablePropertyGenerator().AsSourceGenerator()], parseOptions: (CSharpParseOptions)compilation.SyntaxTrees[0].Options)
            .RunGeneratorsAndUpdateCompilation(compilation, out var after, out _);

        await Assert.That(after.GetDiagnostics().Where(static problem => problem.Severity >= DiagnosticSeverity.Warning).Select(static problem => problem.ToString())).IsEmpty();
        await Assert.That(driver.GetRunResult().GeneratedTrees.Any(static tree => tree.ToString().Contains("            CompleteObservables();\n", StringComparison.Ordinal))).IsTrue();
    }

    /// <summary>Runs the generator.</summary>
    /// <param name="source">The source.</param>
    /// <param name="after">The compilation with what was written.</param>
    /// <returns>The driver.</returns>
    private static GeneratorDriver Run(string source, out Compilation after)
    {
        var compilation = GeneratorRun.Compile(source);
        return Driver((CSharpParseOptions)compilation.SyntaxTrees[0].Options).RunGeneratorsAndUpdateCompilation(compilation, out after, out _);
    }

    /// <summary>Makes a driver that records the steps.</summary>
    /// <param name="options">How the source is parsed.</param>
    /// <returns>The driver.</returns>
    private static CSharpGeneratorDriver Driver(CSharpParseOptions options) =>
        CSharpGeneratorDriver.Create([new ObservablePropertyGenerator().AsSourceGenerator()], parseOptions: options, driverOptions: new(IncrementalGeneratorOutputKind.None, true));

    /// <summary>Gets why each class's step ran.</summary>
    /// <param name="driver">The driver.</param>
    /// <returns>The reasons.</returns>
    private static IncrementalStepRunReason[] Reasons(GeneratorDriver driver) =>
        [.. driver.GetRunResult().Results[0].TrackedSteps[Step].SelectMany(static step => step.Outputs).Select(static output => output.Reason)];
}
