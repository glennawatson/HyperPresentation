// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks the generated half of the app class <c>app.ui.json</c> names.</summary>
public sealed class AppClassGeneratorTests
{
    /// <summary>Where the description of the tests is.</summary>
    private const string DescriptionPath = "/app/app.ui.json";

    /// <summary>A layout of the project.</summary>
    private const string LayoutText = """{ "class": "Sample.MainView", "root": { "type": "Label", "text": "x" } }""";

    /// <summary>The members every description of the tests gives.</summary>
    private const string Members = "\"name\": \"N\", \"id\": \"org.example.app\", \"version\": \"1.0\"";

    /// <summary>What the user writes of an app whose layout makes its content.</summary>
    private const string Half = """
        namespace Sample;

        public partial class App
        {
            partial void ViewCreated(MainView view) => _ = view;
        }
        """;

    /// <summary>What the user writes of an app that adds nothing.</summary>
    private const string Empty = "public partial class App { }";

    /// <summary>A stand-in for a platform project, which declares the class every platform project does.</summary>
    private const string StandInHost = """
        namespace HyperPresentation.Platform;

        public static class PlatformHost
        {
            public static System.StringComparison PathComparison => System.StringComparison.Ordinal;

            public static HyperPresentation.Core.Platform.AppFolders FoldersFor(string applicationId) => throw null!;

            public static HyperPresentation.Windowing.Windows.AccessibleWindow OpenWindow(
                string applicationId,
                HyperPresentation.Windowing.Rendering.RenderBackendPreference preference,
                Microsoft.Extensions.Logging.ILogger logger) => throw null!;

            public static HyperPresentation.Controls.Elements.IMediaPlatform CreateMedia() => throw null!;

            public static System.Threading.Tasks.Task PrepareAsync(System.Threading.CancellationToken cancellationToken) => throw null!;
        }
        """;

    /// <summary>The longest generated text.</summary>
    private const int LongestText = 20;

    /// <summary>Verifies the class has the app's names and opens the main layout.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AnAppWithAMainLayout_CompilesAndOpensIt()
    {
        var run = Run(
            $$"""
            { {{Members}}, "class": "Sample.App", "mainLayout": "MainView.ui.json", "theme": "dark", "singleInstance": true,
              "window": { "width": 300, "height": 200 }, "languages": ["en"], "links": [{ "scheme": "sample" }],
              "fileTypes": [{ "name": "T", "extensions": [".t"], "mediaType": "application/x-t" }] }
            """,
            Half);

        await Assert.That(run.Errors).IsEmpty();
        await Assert.That(run.Source).Contains("public const string Id = \"org.example.app\";");
        await Assert.That(run.Source).Contains("public const bool SingleInstance = true;");
        await Assert.That(run.Source).Contains("global::HyperPresentation.Platform.PlatformHost.FoldersFor(Id);");
        await Assert.That(run.Source).Contains("UiWindowOptions(Name, 300, 200) { Themes = Themes, Palette = Themes.For(global::HyperPresentation.Controls.Theming.ThemeKind.Dark) }");
        await Assert.That(run.Source).Contains("new string[] { \"sample\" }");
        await Assert.That(run.Source).Contains("new string[] { \".t\" }");
        await Assert.That(run.Source).Contains("var view = new global::Sample.MainView();");
    }

    /// <summary>Verifies the themes, density and text size of the description become code that compiles, with names that need escaping.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Themes_BecomeCode()
    {
        var run = Run(
            $$"""
            { {{Members}}, "class": "Sample.App", "mainLayout": "MainView.ui.json", "theme": "highContrastDark", "density": "comfortable", "textSize": 12,
              "themes": {
                "light": { "accent": "#102030", "header": { "background": "#DDDDDD" }, "tones": { "save \"it\"": "#208040" },
                           "styles": { "warning": { "accent": "#80B06000", "radius": 2 }, "plain": {} } },
                "dark": {} } }
            """,
            Half);

        await Assert.That(run.Errors).IsEmpty();
        await Assert.That(run.Source).Contains("Density = global::HyperPresentation.Controls.Theming.ControlDensity.Comfortable, TextPoints = 12 }");
        await Assert.That(run.Source).Contains("Themes.For(global::HyperPresentation.Controls.Theming.ThemeKind.HighContrastDark)");
        await Assert.That(run.Source).Contains("Accent = 0xFF102030u,");
        await Assert.That(run.Source).Contains("Header = new(0xFFDDDDDDu, null),");
        await Assert.That(run.Source).Contains("""new("save \"it\"", 0xFF208040u)""");
        await Assert.That(run.Source).Contains("""new("warning", new() { Background = null, Foreground = null, Accent = 0x80B06000u, Radius = 2 })""");
    }

    /// <summary>Verifies a library that references no platform project gets the content factory and no window methods, and compiles.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WithoutAPlatformProject_NoWindowIsOpened()
    {
        var run = Run($$"""{ {{Members}}, "class": "Sample.App", "mainLayout": "MainView.ui.json" }""", GeneratorRun.Compile(Half), DescriptionPath);

        await Assert.That(run.Errors).IsEmpty();
        await Assert.That(run.Source).Contains("var view = new global::Sample.MainView();");
        await Assert.That(run.Source).DoesNotContain("PlatformHost");
    }

    /// <summary>Verifies the user chooses the renderer and may open the platform window themselves.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TheRendererAndPlatformWindow_CanBeChosen()
    {
        var run = Run(
            $$"""{ {{Members}}, "class": "Sample.App", "mainLayout": "MainView.ui.json" }""",
            """
            namespace Sample;

            public partial class App
            {
                public App() => Renderer = HyperPresentation.Windowing.Rendering.RenderBackendPreference.Cpu;

                partial void OpeningPlatformWindow(
                    HyperPresentation.Windowing.Rendering.RenderBackendPreference preference,
                    ref HyperPresentation.Windowing.Windows.AccessibleWindow? opened) => opened = null;
            }
            """);

        await Assert.That(run.Errors).IsEmpty();
        await Assert.That(run.Source).Contains("opened ?? global::HyperPresentation.Platform.PlatformHost.OpenWindow(Id, preference, shown.Logger)");
        await Assert.That(run.Source).Contains("UiWindow Open() => Open(null);");
        await Assert.That(run.Source).Contains("UiWindow Open(global::HyperPresentation.Windowing.Windows.AccessibleWindow? platformWindow)");
        await Assert.That(run.Source).Contains("var opened = platformWindow;");
        await Assert.That(run.Source).Contains("options.Media ?? global::HyperPresentation.Platform.PlatformHost.CreateMedia()");
        await Assert.That(run.Source).Contains("await global::HyperPresentation.Platform.PlatformHost.PrepareAsync(cancellationToken).ConfigureAwait(true);");
        await Assert.That(run.Source).Contains("await window.RunAsync(cancellationToken).ConfigureAwait(true);");
        await Assert.That(run.Source).Contains("_signals.Watch(window);");
        await Assert.That(run.Source).Contains("SessionEnding => _signals.SessionEnding;");
    }

    /// <summary>Verifies a description with no version gives the class the build's.</summary>
    /// <param name="attribute">The attribute the build writes.</param>
    /// <param name="expected">The version expected.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("[assembly: System.Reflection.AssemblyInformationalVersion(\"2.3.0-beta.1+abc\")]", "2.3.0-beta.1")]
    [Arguments("[assembly: System.Reflection.AssemblyVersion(\"4.5.6.7\")]", "4.5.6.7")]
    [Arguments("[assembly: System.Reflection.AssemblyInformationalVersion(null)][assembly: System.Reflection.AssemblyVersion(\"4.5.6.7\")]", "4.5.6.7")]
    [Arguments("[assembly: System.Reflection.AssemblyTitle(\"Title\")][assembly: System.Reflection.AssemblyVersion(\"4.5.6.7\")]", "4.5.6.7")]
    public async Task NoVersion_TakesTheBuilds(string attribute, string expected)
    {
        var run = Run(
            """{ "name": "N", "id": "org.example.app", "class": "Sample.App", "mainLayout": "MainView.ui.json" }""",
            $"{attribute}\nnamespace Sample {{ public partial class App {{ }} }}");

        await Assert.That(run.Errors).IsEmpty();
        await Assert.That(run.Source).Contains($"Version = \"{expected}\"");
    }

    /// <summary>Verifies an assembly attribute the compiler cannot name does not stop the build's version being found.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NoVersion_AnAttributeThatCannotBeNamed_IsPassedOver()
    {
        var run = Run(
            """{ "name": "N", "id": "org.example.app", "class": "Sample.App", "mainLayout": "MainView.ui.json" }""",
            "[assembly: Missing.Nowhere][assembly: Nowhere(1)][assembly: Nowhere][assembly: System.Reflection.AssemblyVersion(\"4.5.6.7\")]\nnamespace Sample { public partial class App { } }");

        await Assert.That(run.Source).Contains("Version = \"4.5.6.7\"");
    }

    /// <summary>Verifies an app without a main layout must build its own content.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AnAppWithoutAMainLayout_AsksForItsContent()
    {
        var missing = Run($$"""{ {{Members}}, "class": "App" }""", Empty);
        var written = Run(
            $$"""{ {{Members}}, "class": "App", "mainLayout": "None.ui.json" }""",
            "public partial class App { private partial HyperPresentation.Controls.Elements.IElement CreateContent() => null!; }");

        await Assert.That(missing.Errors).Contains("CS8795");
        await Assert.That(written.Errors).IsEmpty();
        await Assert.That(written.Source).DoesNotContain("namespace ");
    }

    /// <summary>Verifies a description that names no class, and a project with none, generate nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WithoutAClass_NothingIsWritten()
    {
        await Assert.That(Run($$"""{ {{Members}} }""", "class C { }").Source).IsEmpty();
        await Assert.That(Run(string.Empty, GeneratorRun.Compile("class C { }"), "/app/other.json").Source).IsEmpty();
    }

    /// <summary>Verifies which texts name a type.</summary>
    /// <param name="text">The text.</param>
    /// <param name="valid">Whether it does.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("App", true)]
    [Arguments("Example.My_App2", true)]
    [Arguments("Ünï.App", true)]
    [Arguments("", false)]
    [Arguments("Example..App", false)]
    [Arguments("Example.2App", false)]
    [Arguments("Example.App<T>", false)]
    [Arguments("Example.My App", false)]
    public async Task IsTypeName_IsDottedIdentifiers(string text, bool valid) =>
        await Assert.That(HyperPresentation.App.Description.AppRules.IsTypeName(text)).IsEqualTo(valid);

    /// <summary>Verifies a project that cannot open a window has the names alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WithoutTheAppLibrary_OnlyTheNamesAreWritten()
    {
        var compilation = GeneratorRun.CompileWithoutHyperPresentation(Empty);
        var run = Run($$"""{ {{Members}}, "class": "App" }""", compilation, DescriptionPath);

        await Assert.That(run.Errors).IsEmpty();
        await Assert.That(run.Source).Contains("public const string Name = \"N\";");
        await Assert.That(run.Source).DoesNotContain("Run()");
    }

    /// <summary>Fuzzes the generator with any publisher and description: what it writes always compiles.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyText_IsWrittenAsALiteral() =>
        Gen.Select(Gen.String[0, LongestText], Gen.String[0, LongestText]).Sample(
            static (publisher, description) =>
            {
                var quotedPublisher = System.Text.Json.JsonSerializer.Serialize(publisher);
                var quotedDescription = System.Text.Json.JsonSerializer.Serialize(description);
                var text = $$"""{ {{Members}}, "class": "App", "publisher": {{quotedPublisher}}, "description": {{quotedDescription}} }""";
                var run = Run(text, GeneratorRun.CompileWithoutHyperPresentation(Empty), DescriptionPath);
                if (run.Errors.Length > 0)
                {
                    throw new InvalidOperationException(run.Errors);
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Compiles an app head: the source, referencing the stand-in platform project.</summary>
    /// <param name="source">The user's source.</param>
    /// <returns>The compilation.</returns>
    private static CSharpCompilation Head(string source) =>
        GeneratorRun.Compile(source).AddReferences(GeneratorRun.Compile(StandInHost).WithAssemblyName(nameof(StandInHost)).ToMetadataReference());

    /// <summary>Runs the generator over a description and the layout.</summary>
    /// <param name="description">The description's text.</param>
    /// <param name="source">The user's source.</param>
    /// <returns>What was written, and the compile's errors.</returns>
    private static Outcome Run(string description, string source) => Run(description, Head(source), DescriptionPath);

    /// <summary>Runs the generators over a description and the layout.</summary>
    /// <param name="description">The description's text.</param>
    /// <param name="compilation">The compilation.</param>
    /// <param name="path">The description's path.</param>
    /// <returns>What was written, and the compile's errors.</returns>
    private static Outcome Run(string description, CSharpCompilation compilation, string path)
    {
        var withLayout = compilation.GetTypeByMetadataName("HyperPresentation.Controls.Elements.IElement") is not null;
        AdditionalText[] files = withLayout
            ? [new LayoutText(path, description), new LayoutText("/app/MainView.ui.json", LayoutText)]
            : [new LayoutText(path, description)];
        var driver = CSharpGeneratorDriver.Create(
                [new AppClassGenerator().AsSourceGenerator(), new LayoutGenerator().AsSourceGenerator()],
                files,
                (CSharpParseOptions)compilation.SyntaxTrees[0].Options)
            .RunGeneratorsAndUpdateCompilation(compilation, out var output, out _);
        var written = string.Empty;
        foreach (var tree in driver.GetRunResult().GeneratedTrees)
        {
            if (tree.FilePath.EndsWith("AppClass.g.cs", StringComparison.Ordinal))
            {
                written = tree.ToString();
            }
        }

        var errors = output.GetDiagnostics().Where(static problem => problem.Severity == DiagnosticSeverity.Error).Select(static problem => problem.Id);
        return new(written, string.Join(' ', errors.Distinct()));
    }

    /// <summary>What a run gave.</summary>
    /// <param name="Source">The app class, or empty.</param>
    /// <param name="Errors">The ids of the compile's errors.</param>
    private sealed record Outcome(string Source, string Errors);
}
