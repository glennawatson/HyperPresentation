// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>
/// Checks the element members the element generator writes for each shape of control: a plain element, a panel and a row view, sealed
/// or not, in a namespace or not, with or without its own release and the field setters it calls.
/// </summary>
public sealed class ElementGeneratorTests
{
    /// <summary>A sealed horizontal panel that releases its own resources and calls both field setters.</summary>
    private const string Panel = """
        namespace Sample;

        using HyperPresentation.Controls.Elements;
        using HyperPresentation.Core.Layout;

        [GeneratedElement(ElementShape.Children, Orientation.Horizontal)]
        public sealed partial class Strip
        {
            private int _gap;
            private int _tone;

            public int Gap { get => _gap; set => _ = SetLayout(ref _gap, value); }

            public int Tone { get => _tone; set => _ = SetPaint(ref _tone, value); }

            private void Release() => Helper.Note();
        }

        internal static class Helper
        {
            public static void Note() { }
        }
        """;

    /// <summary>A row view that is not sealed and has no release of its own, calling a method by its plain name.</summary>
    private const string Rows = """
        namespace Sample;

        using HyperPresentation.Controls.Elements;

        [GeneratedElement(ElementShape.Rows)]
        public partial class Rows
        {
            public int RowCount => Twice(1);

            public int CurrentRow { get; private set; } = -1;

            public void ChooseRow(int row) => CurrentRow = row;

            public void ActivateRow() { }

            private static int Twice(int value) => value * 2;
        }
        """;

    /// <summary>A sealed plain element in the global namespace that releases its own resources.</summary>
    private const string Global = """
        using HyperPresentation.Controls.Elements;

        [GeneratedElement(ElementShape.Plain)]
        public sealed partial class Plain
        {
            private void Release() { }
        }
        """;

    /// <summary>Verifies that a panel, a row view and a plain element in the global namespace each get members that compile.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EveryShape_Compiles()
    {
        var outcome = await GeneratorRun.RunFiles([], Panel, Rows, Global);
        var elements = outcome.Elements;

        await Assert.That(outcome.Errors).IsEmpty();
        await Assert.That(elements).Contains("public partial class Strip : IPanel");
        await Assert.That(elements).Contains("new(Orientation.Horizontal)");
        await Assert.That(elements).Contains("Panels.DisposeChildren(this);");
        await Assert.That(elements).Contains("private bool SetPaint<T>");
        await Assert.That(elements).Contains("private bool SetLayout<T>");
        await Assert.That(elements).Contains("public partial class Rows : IRowView");
        await Assert.That(elements).Contains("private readonly RowViewState _rowViewState = new();");
        await Assert.That(elements).Contains("_elementState.ContextMenu?.Dispose();");
        await Assert.That(elements).Contains("public Menu? ContextMenu");
        await Assert.That(elements).Contains("GC.SuppressFinalize(this);");
        await Assert.That(elements).Contains("public partial class Plain : IElement");
        await Assert.That(elements).Contains("            Release();");
    }

    /// <summary>
    /// Verifies that an attribute whose arguments cannot be read, missing or naming nothing, still gives a plain element rather than
    /// stopping the generator; the compiler reports the attribute itself.
    /// </summary>
    /// <param name="attribute">The attribute as written.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("[GeneratedElement]")]
    [Arguments("[GeneratedElement(Missing.Shape, Missing.Way)]")]
    public async Task UnreadableArguments_GiveAPlainElement(string attribute)
    {
        var source = $$"""
            using HyperPresentation.Controls.Elements;

            {{attribute}}
            public sealed partial class Odd { }
            """;

        var outcome = await GeneratorRun.RunFiles([], source);

        await Assert.That(outcome.Elements).Contains("public partial class Odd : IElement");
    }
}
