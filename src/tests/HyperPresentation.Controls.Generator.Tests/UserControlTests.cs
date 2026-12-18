// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks that an app's own controls get the same layout support whether they are in the project or in an assembly it references.</summary>
public sealed class UserControlTests
{
    /// <summary>A leaf control and a container, built from built-in ones.</summary>
    private const string Controls = """
        using System.ComponentModel.DataAnnotations;
        using HyperPresentation.Controls.Elements;

        namespace Acme;

        public sealed partial class Stars : IGenerated, IHorizontal, IComposedControl
        {
            public Stars() => Add(new Label());

            [Required] public string Caption { get; set; } = "";
            [Range(0, 5)] public int Count { get; set; }
            public void Pick([Range(0, 5)] int count) => Count = count;
        }

        public sealed partial class Frame : IGenerated, IPanel
        {
            [StringLength(8)] public string Heading { get; set; } = "";
        }
        """;

    /// <summary>A layout of both controls with nothing wrong.</summary>
    private const string Good = """
        { "type": "Acme.Frame", "heading": "Rating", "spacing": 2, "toolTip": "t", "children": [
            { "type": "Acme.Stars", "name": "stars", "caption": { "bind": "Title", "mode": "oneTime" }, "count": 3 },
            { "type": "Button", "text": "Ok" } ] }
        """;

    /// <summary>Verifies controls of the project and of a referenced assembly are made, set and bound.</summary>
    /// <param name="referenced">Whether the controls are in a referenced assembly.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task OwnControls_AreMadeAndSet(bool referenced)
    {
        var outcome = await Run(referenced, Good);

        await Assert.That(outcome.Ids).IsEmpty();
        await Assert.That(outcome.Errors).IsEmpty();
        await Assert.That(outcome.Generated).Contains("public global::Acme.Stars Stars");
        await Assert.That(outcome.Generated).Contains("Spacing = 2");
        await Assert.That(outcome.Generated).Contains("ToolTip = \"t\"");
    }

    /// <summary>Verifies a layout of own controls is held to the same rules as one of built-in ones.</summary>
    /// <param name="root">The layout's top element.</param>
    /// <param name="id">The diagnostic expected.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("""{ "type": "Acme.Stars", "caption": "c", "count": 6 }""", "HUI029")]
    [Arguments("""{ "type": "Acme.Stars" }""", "HUI032")]
    [Arguments("""{ "type": "Acme.Stars", "caption": "c", "children": [ { "type": "Label" } ] }""", "HUI013")]
    [Arguments("""{ "type": "Acme.Stars", "caption": "c", "contentView": "Title" }""", "HUI026")]
    [Arguments("""{ "type": "Acme.Frame", "heading": "much too long" }""", "HUI029")]
    [Arguments("""{ "type": "Acme.Frame", "colour": 1 }""", "HUI004")]
    [Arguments("""{ "type": "Acme.Frame", "width": -1 }""", "HUI029")]
    [Arguments("""{ "type": "Acme.Frame", "padding": -1 }""", "HUI029")]
    [Arguments("""{ "type": "Acme.Stars", "caption": "c", "step": 1 }""", "HUI004")]
    public async Task OwnControls_AreHeldToTheRules(string root, string id)
    {
        foreach (var referenced in (bool[])[false, true])
        {
            var outcome = await Run(referenced, root);

            await Assert.That(string.Join(',', outcome.Ids)).IsEqualTo(id);
        }
    }

    /// <summary>Verifies a built-in control made of its own parts takes no children or views from a layout.</summary>
    /// <param name="type">The control.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("BlockList")]
    [Arguments("ColorEditor")]
    [Arguments("KeyBindingEditor")]
    [Arguments("MediaBar")]
    [Arguments("MediaPlayer")]
    [Arguments("PropertyGrid")]
    public async Task BuiltInComposedControls_TakeNoChildren(string type)
    {
        var children = await GeneratorRun.Run(GeneratorRun.Layout($$"""{ "type": "{{type}}", "children": [ { "type": "Label" } ] }"""), GeneratorRun.Model);
        var views = await GeneratorRun.Run(GeneratorRun.Layout($$"""{ "type": "{{type}}", "contentView": "Title" }"""), GeneratorRun.Model);

        await Assert.That(string.Join(',', children.Ids)).IsEqualTo("HUI013");
        await Assert.That(string.Join(',', views.Ids)).IsEqualTo("HUI026");
    }

    /// <summary>Verifies constants given to a referenced control in C# are held to its limits.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReferencedControl_IsCheckedInCode()
    {
        const string Use = "public static class Use { public static void Run() { var stars = new Acme.Stars { Count = 9 }; stars.Pick(-1); } }";
        var compilation = GeneratorRun.Compile(Use).AddReferences(await Library());

        var found = await compilation.WithAnalyzers([new ApiUsageAnalyzer()]).GetAnalyzerDiagnosticsAsync();

        await Assert.That(found.Count(static problem => problem.Id == "HUI101")).IsEqualTo(1 + 1);
    }

    /// <summary>Runs a layout with the controls in the project or behind a reference.</summary>
    /// <param name="referenced">Whether the controls are in a referenced assembly.</param>
    /// <param name="root">The layout's top element.</param>
    /// <returns>The outcome.</returns>
    private static async Task<GeneratorOutcome> Run(bool referenced, string root)
    {
        var layout = GeneratorRun.Layout(root);
        if (!referenced)
        {
            return await GeneratorRun.Run(layout, GeneratorRun.Model, Controls);
        }

        var compilation = GeneratorRun.Compile(GeneratorRun.Model).AddReferences(await Library());
        return await GeneratorRun.RunOn(compilation, [new LayoutText(GeneratorRun.LayoutPath, layout)], new([]));
    }

    /// <summary>Builds the controls into an assembly of their own, as a control library's build does.</summary>
    /// <returns>A reference to it.</returns>
    private static async Task<MetadataReference> Library()
    {
        var built = await GeneratorRun.RunOn(GeneratorRun.Compile(Controls).WithAssemblyName("Acme.Controls"), [], new([]));
        await using var image = new MemoryStream();
        var emitted = built.Compilation.Emit(image);

        await Assert.That(emitted.Success).IsTrue();
        return MetadataReference.CreateFromImage(image.ToArray());
    }
}
