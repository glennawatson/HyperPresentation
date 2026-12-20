// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>
/// Checks the marks on the code the generators write: each generated member says a generator wrote it and is left out of code
/// coverage, and the class a hand-written part shares carries neither mark, so its own code stays in coverage.
/// </summary>
public sealed class GeneratedMarkingTests
{
    /// <summary>The generated-code attribute's full name.</summary>
    private const string GeneratedCode = "System.CodeDom.Compiler.GeneratedCodeAttribute";

    /// <summary>The attribute that leaves code out of coverage, by its full name.</summary>
    private const string CoverageExclusion = "System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverageAttribute";

    /// <summary>A layout with a named element and a binding, in a class with a hand-written part.</summary>
    private const string Layout = """{ "type": "Column", "children": [ { "type": "Label", "name": "Heading", "text": { "bind": "Title" } } ] }""";

    /// <summary>The hand-written part of the layout's class.</summary>
    private const string View = "namespace Sample; public partial class View { public int Own => 1; }";

    /// <summary>The number of classes in <see cref="ElementSources"/>, with those that hold the observables of the two that have properties.</summary>
    private const int ElementClassCount = 5;

    /// <summary>A sealed panel, a row view and a plain element, each with hand-written members beside the generated ones.</summary>
    private static readonly string[] ElementSources =
    [
        """
        namespace Sample;

        using HyperPresentation.Controls.Elements;
        using HyperPresentation.Core.Layout;

        public sealed partial class Strip : IGenerated, IPanel
        {
            private int _gap;

            public int Gap { get => _gap; set => _ = SetLayout(ref _gap, value); }

            private void Release() { }
        }

        public partial class Rows : IGenerated, IRowView
        {
            private int _tone;

            public int Tone { get => _tone; set => _ = SetPaint(ref _tone, value); }

            public int RowCount => 1;

            public int CurrentRow { get; private set; } = -1;

            public void ChooseRow(int row) => CurrentRow = row;

            public void ActivateRow() { }
        }

        public sealed partial class Plain : IGenerated
        {
        }
        """,
    ];

    /// <summary>Verifies that every generated member of an element class has the generated-code and coverage marks, except a field, which has only the first.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ElementMembers_AreMarkedGeneratedAndExcludedFromCoverage()
    {
        var outcome = await GeneratorRun.RunFiles([], ElementSources);

        var members = GeneratedMembers(outcome.Compilation, ".ElementGenerator");

        await Assert.That(outcome.Errors).IsEmpty();
        await Assert.That(members.Count).IsGreaterThan(0);
        await AssertMarked(members, typeof(ElementGenerator).Assembly.GetName());
    }

    /// <summary>Verifies that the generated parts of an element class carry no marks on the class itself, so the hand-written parts stay in coverage.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ElementClass_HasNoGeneratedOrCoverageMark()
    {
        var outcome = await GeneratorRun.RunFiles([], ElementSources);

        var classes = GeneratedClasses(outcome.Compilation, ".ElementGenerator");

        await Assert.That(classes.Count).IsEqualTo(ElementClassCount);
        foreach (var type in classes)
        {
            await Assert.That(Names(type.GetAttributes())).DoesNotContain(GeneratedCode);
            await Assert.That(Names(type.GetAttributes())).DoesNotContain(CoverageExclusion);
        }
    }

    /// <summary>Verifies that every generated member of a layout's class has the generated-code and coverage marks.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LayoutMembers_AreMarkedGeneratedAndExcludedFromCoverage()
    {
        var outcome = await GeneratorRun.Run(GeneratorRun.Layout(Layout), GeneratorRun.Model, View);

        var members = GeneratedMembers(outcome.Compilation, ".LayoutGenerator");

        await Assert.That(outcome.Errors).IsEmpty();
        await Assert.That(members.Count).IsGreaterThan(0);
        await AssertMarked(members, typeof(LayoutGenerator).Assembly.GetName());
    }

    /// <summary>Verifies that a layout's class carries no generated-code or coverage mark, as its hand-written part shares it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LayoutClass_HasNoGeneratedOrCoverageMark()
    {
        var outcome = await GeneratorRun.Run(GeneratorRun.Layout(Layout), GeneratorRun.Model, View);

        var classes = GeneratedClasses(outcome.Compilation, ".LayoutGenerator");

        await Assert.That(classes.Count).IsEqualTo(1);
        await Assert.That(Names(classes[0].GetAttributes())).DoesNotContain(GeneratedCode);
        await Assert.That(Names(classes[0].GetAttributes())).DoesNotContain(CoverageExclusion);
    }

    /// <summary>Verifies that the hand-written members of a partial class are not marked.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HandWrittenMembers_AreNotMarked()
    {
        var outcome = await GeneratorRun.Run(GeneratorRun.Layout(Layout), GeneratorRun.Model, View);

        var own = outcome.Compilation.GetTypeByMetadataName("Sample.View")!.GetMembers("Own")[0];

        await Assert.That(own.GetAttributes()).IsEmpty();
    }

    /// <summary>Finds the declared classes of the files one generator wrote.</summary>
    /// <param name="compilation">The compilation with the generated code in it.</param>
    /// <param name="generator">A part of the generator's name, as it appears in a generated file's path.</param>
    /// <returns>The classes.</returns>
    private static List<INamedTypeSymbol> GeneratedClasses(Compilation compilation, string generator)
    {
        var classes = new List<INamedTypeSymbol>();
        foreach (var tree in GeneratedTrees(compilation, generator))
        {
            var model = compilation.GetSemanticModel(tree);
            foreach (var declaration in tree.GetRoot().DescendantNodes().OfType<ClassDeclarationSyntax>())
            {
                classes.Add((INamedTypeSymbol)model.GetDeclaredSymbol(declaration)!);
            }
        }

        return classes;
    }

    /// <summary>Finds the members the files of one generator declare with a body or a value, which are the members the generator wrote and not a declaration its user completes.</summary>
    /// <param name="compilation">The compilation with the generated code in it.</param>
    /// <param name="generator">A part of the generator's name, as it appears in a generated file's path.</param>
    /// <returns>The members.</returns>
    private static List<ISymbol> GeneratedMembers(Compilation compilation, string generator)
    {
        var members = new List<ISymbol>();
        foreach (var tree in GeneratedTrees(compilation, generator))
        {
            var model = compilation.GetSemanticModel(tree);
            foreach (var node in tree.GetRoot().DescendantNodes())
            {
                if (node is PropertyDeclarationSyntax
                    or MethodDeclarationSyntax { Body: not null }
                    or MethodDeclarationSyntax { ExpressionBody: not null }
                    or VariableDeclaratorSyntax { Parent.Parent: FieldDeclarationSyntax })
                {
                    members.Add(model.GetDeclaredSymbol(node)!);
                }
            }
        }

        return members;
    }

    /// <summary>Finds the files one generator wrote.</summary>
    /// <param name="compilation">The compilation with the generated code in it.</param>
    /// <param name="generator">A part of the generator's name, as it appears in a generated file's path.</param>
    /// <returns>The syntax trees.</returns>
    private static List<SyntaxTree> GeneratedTrees(Compilation compilation, string generator) =>
        [.. compilation.SyntaxTrees.Where(tree => tree.FilePath.Contains(generator, StringComparison.Ordinal))];

    /// <summary>Gets the full names of the attributes' classes.</summary>
    /// <param name="attributes">The attributes.</param>
    /// <returns>The names.</returns>
    private static List<string> Names(IEnumerable<AttributeData> attributes) =>
        [.. attributes.Select(static attribute => attribute.AttributeClass!.ToDisplayString())];

    /// <summary>Checks that each member has the generated-code attribute with the generator's name and version, and the coverage exclusion unless it is a field.</summary>
    /// <param name="members">The members.</param>
    /// <param name="generator">The generator's assembly name.</param>
    /// <returns>A task representing the asynchronous check.</returns>
    private static async Task AssertMarked(List<ISymbol> members, System.Reflection.AssemblyName generator)
    {
        foreach (var member in members)
        {
            var attributes = member.GetAttributes();
            List<AttributeData> generated = [.. attributes.Where(static attribute => attribute.AttributeClass!.ToDisplayString() == GeneratedCode)];

            await Assert.That(generated.Count).IsEqualTo(1).Because(member.Name);
            await Assert.That(generated[0].ConstructorArguments[0].Value).IsEqualTo(generator.Name);
            await Assert.That(generated[0].ConstructorArguments[1].Value).IsEqualTo(generator.Version!.ToString());
            await Assert.That(Names(attributes).Contains(CoverageExclusion)).IsEqualTo(member is not IFieldSymbol).Because(member.Name);
        }
    }
}
