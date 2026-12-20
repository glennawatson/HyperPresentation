// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Generator;

namespace HyperPresentation.Controls.Analyzers.Tests;

/// <summary>Checks the layout's <c>theme</c> member: a theme's name, or a binding to a view model's theme.</summary>
public sealed class WindowThemeLayoutTests
{
    /// <summary>A view model with a theme and a name.</summary>
    private const string Model = """
        namespace Sample;

        public sealed class Look : System.ComponentModel.INotifyPropertyChanged
        {
            public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
            public HyperPresentation.Controls.Theming.ThemeKind Theme { get; set; }
            public string Name { get; set; } = "";
        }
        """;

    /// <summary>The theme type, as the generated code names it.</summary>
    private const string Kind = "global::HyperPresentation.Controls.Theming.ThemeKind";

    /// <summary>The element types alone, which make a project the generators read without the theme type.</summary>
    private const string ElementStubs = """
        namespace HyperPresentation.Controls.Elements
        {
            public interface IElement { }
            public interface IPanel : IElement { }
        }
        """;

    /// <summary>Verifies that a theme written by name is held by the built tree for its window, with no view model needed.</summary>
    /// <param name="name">The theme's name, as a layout writes an enum member.</param>
    /// <param name="member">The member of the theme the generated code names.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("dark", "Dark")]
    [Arguments("highContrast", "HighContrast")]
    [Arguments("highContrastDark", "HighContrastDark")]
    [Arguments("system", "System")]
    public async Task Theme_WrittenByName_FollowsThatTheme(string name, string member)
    {
        var outcome = await Run($$"""{ "class": "Sample.LookView", "theme": "{{name}}", "root": { "type": "Column" } }""");

        await Assert.That(outcome.Ids).IsEmpty();
        await Assert.That(outcome.Errors).IsEmpty();
        await Assert.That(outcome.Generated).Contains($"element0.ElementState.WaitingTheme = {Kind}.{member};");
    }

    /// <summary>Verifies that a theme bound to a view model's theme follows its path.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Theme_Bound_FollowsThePath()
    {
        var outcome = await Run("""{ "class": "Sample.LookView", "viewModel": "Sample.Look", "theme": { "bind": "Theme" }, "root": { "type": "Column" } }""");

        await Assert.That(outcome.Ids).IsEmpty();
        await Assert.That(outcome.Errors).IsEmpty();
        await Assert.That(outcome.Generated).Contains("WindowThemes.Follow(Content, ");
    }

    /// <summary>Verifies that a theme that is no theme's name, or not bound to a theme, is reported by its rule.</summary>
    /// <param name="theme">The member's value.</param>
    /// <param name="rule">The rule expected.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("\"purple\"", "HUI016")]
    [Arguments("3", "HUI005")]
    [Arguments("{ }", "HUI005")]
    [Arguments("""{ "bind": "Name" }""", "HUI010")]
    public async Task ThemeMistake_IsReported(string theme, string rule)
    {
        var outcome = await Run($$"""{ "class": "Sample.LookView", "viewModel": "Sample.Look", "theme": {{theme}}, "root": { "type": "Column" } }""");

        await Assert.That(outcome.Ids).Contains(rule);
    }

    /// <summary>Verifies that a theme bound to a path needs a view model.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ThemeBound_WithoutAViewModel_IsReported()
    {
        var outcome = await Run("""{ "class": "Sample.LookView", "theme": { "bind": "Theme" }, "root": { "type": "Column" } }""");

        await Assert.That(outcome.Ids).Contains(Diagnostics.NoViewModel.Id);
    }

    /// <summary>Verifies that a theme is reported as an unknown member where the project has no theme type to write it as.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Theme_WithoutTheThemeType_IsReportedAsUnknown()
    {
        var compilation = GeneratorRun.CompileWithoutHyperPresentation(ElementStubs);
        var layout = new LayoutText(GeneratorRun.LayoutPath, """{ "class": "Sample.LookView", "theme": "dark", "root": { "type": "Column" } }""");

        var outcome = await AnalyzerRun.RunOn(compilation, [layout], new([]));

        await Assert.That(outcome.Ids).Contains(Diagnostics.UnknownMember.Id);
    }

    /// <summary>Runs the generator over a layout and the model.</summary>
    /// <param name="layout">The layout.</param>
    /// <returns>The outcome.</returns>
    private static Task<AnalyzerOutcome> Run(string layout) => AnalyzerRun.Run(layout, Model);
}
