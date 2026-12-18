// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks what the hand-written half of a layout-declared control can declare and have the layout reach.</summary>
public sealed class ControlHandWrittenHalfTests
{
    /// <summary>A control whose layout names private members of its class.</summary>
    private const string Control = """
        {
          "class": "Sample.Pager",
          "control": {
            "properties": { "title": { "type": "string", "required": true, "localizable": true }, "page": "int", "hint": "string" },
            "services": { "store": "object" }
          },
          "root": { "type": "Column", "children": [
            { "type": "Label", "text": { "bind": "Summary" } },
            { "type": "Button", "text": "Next", "clicked": "Step" },
            { "type": "TextField", "text": { "bind": "Draft", "mode": "twoWay" } },
            { "type": "ListView", "itemList": { "bind": "Names", "activated": "Open" } }
          ] }
        }
        """;

    /// <summary>The hand-written half: partial properties other generators can see, and private members the layout names.</summary>
    private const string Half = """
        using System.ComponentModel;
        using System.ComponentModel.DataAnnotations;

        namespace Sample;

        public partial class Pager
        {
            [Required]
            [Localizable(true)]
            public partial string Title { get; set; }

            public partial int Page { get; set; }

            public partial object? Store { get; set; }

            public string[] Names { get; } = [];

            private string Summary => Title + Page;

            private string Draft { get; set; } = "";

            private void Step() => Page++;

            private void Open(string name) => Title = name;
        }
        """;

    /// <summary>Verifies the two halves compile with no problem, the generated half completing the partial properties.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PartialPropertiesAndPrivateMembers_Compile()
    {
        var outcome = await GeneratorRun.RunFiles([new LayoutText("/project/Pager.ui.json", Control)], Half);

        await Assert.That(outcome.Problems.Select(static problem => problem.ToString())).IsEmpty();
        await Assert.That(outcome.Compilation.GetDiagnostics().Where(static problem => problem.Severity >= DiagnosticSeverity.Warning)).IsEmpty();
        await Assert.That(outcome.Compilation.SyntaxTrees.Any(static tree => tree.ToString().Contains("public partial string Title", StringComparison.Ordinal))).IsTrue();
    }

    /// <summary>Verifies a member written again by hand, not as a partial property, is left to the compiler to refuse.</summary>
    /// <param name="member">The member.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("public int Page;")]
    [Arguments("public int Page { get; set; }")]
    public async Task MemberWrittenAgain_IsRefusedByTheCompiler(string member)
    {
        const string Small = """{ "class": "Sample.Pager", "control": { "properties": { "page": "int" } }, "root": { "type": "Column" } }""";

        var outcome = await GeneratorRun.RunFiles([new LayoutText("/project/Pager.ui.json", Small)], $"namespace Sample; public partial class Pager {{ {member} }}");

        await Assert.That(outcome.Compilation.GetDiagnostics().Any(static problem => problem.Id == "CS0102")).IsTrue();
    }

    /// <summary>Verifies a view that is no control still cannot reach a private member of its view model.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PrivateMemberOfAViewModel_IsStillRefused()
    {
        const string View = """{ "class": "Sample.Screen", "viewModel": "Sample.Model", "root": { "type": "Button", "clicked": "Step" } }""";

        var outcome = await GeneratorRun.RunFiles([new LayoutText("/project/Screen.ui.json", View)], "namespace Sample; public sealed class Model { private void Step() { } }");

        await Assert.That(outcome.Ids).Contains("HUI009");
    }
}
