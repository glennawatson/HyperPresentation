// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks the properties written for the objects a project gives its property grids, found in its code and in its layouts.</summary>
public sealed class PropertySourceGeneratorTests
{
    /// <summary>The step that finds the types.</summary>
    private const string Sources = "PropertySources";

    /// <summary>The call that registers the settings.</summary>
    private const string RegistersSettings = "PropertySources.Register<global::Sample.Settings>(static target =>";

    /// <summary>Settings with one property of each kind, and members no grid shows.</summary>
    private const string Settings = """
        using System.ComponentModel;
        using System.ComponentModel.DataAnnotations;
        using HyperPresentation.Controls.PropertyEditing;

        namespace Sample;

        public enum Fit { Page, [Display(Name = "Full width")] Width }

        [System.Flags]
        public enum Marks { None = 0, Bold = 1, Italic = 2 }

        public static class Names { public static string Heading => "Heading"; }

        public sealed class OwnEditor : IPropertyEditor<int>
        {
            public HyperPresentation.Controls.Elements.IElement Create(PropertySlot<int> slot) => new HyperPresentation.Controls.Elements.Label();
        }

        public abstract class Base { public int FromBase { get; set; } public virtual string Again { get; set; } = ""; }

        public class Settings : Base
        {
            [Display(Name = nameof(Names.Heading), ResourceType = typeof(Names), Description = "What it is called", GroupName = "General", Order = 1)]
            public string Title { get; set; } = "";
            public string? Note { get; set; }
            [DataType(DataType.MultilineText)] public string Story { get; set; } = "";
            [PasswordPropertyText(true)] public string Pin { get; set; } = "";
            [DataType(DataType.Password)] public string Phrase { get; set; } = "";
            [Range(0.5, 3)] public double Zoom { get; set; }
            [Range(1, 9)] public int Level { get; set; }
            [MaxLength(5)] public string Code { get; set; } = "";
            [AllowedValues(1, 2)] public int Columns { get; set; }
            [AllowedValues("a", null)] public string? Letter { get; set; }
            [Editor(typeof(OwnEditor), typeof(IPropertyEditor<int>))] public int Own { get; set; }
            public bool IsOn { get; set; }
            public Fit Fit { get; set; }
            public Fit? MaybeFit { get; set; }
            public Marks Marks { get; set; }
            public long Bytes { get; set; }
            public int? Maybe { get; set; }
            public System.Guid Id { get; set; }
            public System.DateOnly Day { get; set; }
            public System.DateOnly? MaybeDay { get; set; }
            public System.TimeOnly Time { get; set; }
            public System.TimeOnly? MaybeTime { get; set; }
            public object? Anything { get; set; }
            public object[]? Several { get; set; }
            public int @class { get; set; }
            public string HTMLText { get; set; } = "";
            [ReadOnly(true)] public int Fixed { get; set; }
            [Editable(false)] public int Uneditable { get; set; }
            public int Once { get; init; }
            public int Own2 { get; private set; }
            public override string Again { get; set; } = "";
            [Browsable(false)] public int Hidden { get; set; }
            [Display(AutoGenerateField = false)] public int Skipped { get; set; }
            public System.IObservable<int>? Changes { get; }
            public System.Windows.Input.ICommand? Save { get; }
            public System.Action? Done { get; set; }
            public static int Shared { get; set; }
            internal int Secret { get; set; }
            public int WriteOnly { set { } }
            public int this[int index] => index;
        }

        public sealed class MoreSettings : Settings { public int More { get; set; } }
        """;

    /// <summary>Settings whose attributes and types are the less usual ones.</summary>
    private const string Unusual = """
        using System.ComponentModel;
        using System.ComponentModel.DataAnnotations;

        namespace Sample;

        public interface ISettings { int Level { get; set; } }

        public class Code : System.IParsable<Code>
        {
            public static Code Parse(string text, System.IFormatProvider? provider) => new();
            public static bool TryParse(string? text, System.IFormatProvider? provider, out Code result) { result = new(); return true; }
        }

        public readonly struct CodeReader : System.IParsable<Code>
        {
            public static Code Parse(string text, System.IFormatProvider? provider) => new();
            public static bool TryParse(string? text, System.IFormatProvider? provider, out Code result) { result = new(); return true; }
        }

        public sealed class Settings : ISettings
        {
            [DisplayName("How deep"), Category("Depth"), Description("The level shown")] public int Level { get; set; }
            [DisplayName(null!)] public int Unnamed { get; set; }
            [Browsable(true)] public int Shown { get; set; }
            [Range(0.0, double.PositiveInfinity)] public double Width { get; set; }
            [Range(double.NaN, 1.0)] public double Share { get; set; }
            [Range(typeof(decimal), "1", "2")] public decimal Price { get; set; }
            public int PageID { get; set; }
            public CodeReader Reader { get; set; }
            public System.Collections.Generic.KeyValuePair<int, int>? Pair { get; set; }
        }
        """;

    /// <summary>Code that gives the settings to a grid.</summary>
    private const string Given = """
        namespace Sample;

        public static class Page
        {
            public static HyperPresentation.Controls.Elements.PropertyGrid Make(Settings settings) => new() { Target = settings };
        }
        """;

    /// <summary>The members a grid leaves out.</summary>
    private static readonly string[] LeftOut = ["Hidden", "Skipped", "Changes", "Save", "Done", "Shared", "Secret", "WriteOnly", "this[]"];

    /// <summary>Verifies the code written for every kind of property compiles, and each has its own editor, name and limits.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EveryKindOfProperty_IsWritten()
    {
        var (written, errors) = Run(Settings, Given);

        using (Assert.Multiple())
        {
            await Assert.That(string.Join('\n', errors)).IsEqualTo(string.Empty);
            await Assert.That(written).Contains(RegistersSettings);
            await Assert.That(Item(written, "Title")).Contains("DisplayName = global::Sample.Names.@Heading,")
                .And.Contains("Category = \"General\",").And.Contains("Description = \"What it is called\",");
            await Assert.That(Item(written, "Note")).Contains("() => target.@Note ?? string.Empty");
            await Assert.That(Item(written, "Story")).Contains("PropertyEditors.MultiLineText");
            await Assert.That(Item(written, "Pin")).Contains("PropertyEditors.Password");
            await Assert.That(Item(written, "Phrase")).Contains("PropertyEditors.Password");
            await Assert.That(Item(written, "Zoom")).Contains("NumberPropertyEditor<double>()").And.Contains("Minimum = 0.5D,").And.Contains("Maximum = 3D,");
            await Assert.That(Item(written, "Level")).Contains("NumberPropertyEditor<int>()").And.Contains("Minimum = 1,").And.Contains("Maximum = 9,");
            await Assert.That(Item(written, "Code")).Contains("MaxLength = 5,");
            await Assert.That(Item(written, "Columns")).Contains("PropertyEditors.Choice<int>(new(\"1\", 1), new(\"2\", 2))");
            await Assert.That(Item(written, "Letter")).Contains("PropertyEditors.Choice<string>(new(\"a\", \"a\"), new(\"\", ");
            await Assert.That(Item(written, "Own")).Contains("new global::Sample.OwnEditor()");
            await Assert.That(Item(written, "IsOn")).Contains("PropertyEditors.Toggle").And.Contains("DisplayName = \"Is on\",");
            await Assert.That(Item(written, "Fit")).Contains("new(\"Page\", global::Sample.Fit.@Page), new(\"Full width\", global::Sample.Fit.@Width)");
            await Assert.That(Item(written, "MaybeFit")).Contains("new(string.Empty, null), new(\"Page\", ");
            await Assert.That(Item(written, "Marks")).Contains("ReadOnlyPropertyEditor<global::Sample.Marks>()");
            await Assert.That(Item(written, "Bytes")).Contains("ParsedPropertyEditor<long>()");
            await Assert.That(Item(written, "Maybe")).Contains("OptionalPropertyEditor<int>()");
            await Assert.That(Item(written, "Id")).Contains("ParsedPropertyEditor<global::System.Guid>()");
            await Assert.That(Item(written, "MaybeDay")).Contains("PropertyEditors.Date");
            await Assert.That(Item(written, "MaybeTime")).Contains("PropertyEditors.Time");
            await Assert.That(Item(written, "Several")).Contains("ReadOnlyPropertyEditor<object[]?>()");
            await Assert.That(Item(written, "HTMLText")).Contains("DisplayName = \"HTML text\",");
        }
    }

    /// <summary>Verifies the older attributes name a property, a range with no end has none, and a value text cannot make is shown.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnusualProperties_AreWritten()
    {
        var (written, errors) = Run(Unusual, Given);

        using (Assert.Multiple())
        {
            await Assert.That(string.Join('\n', errors)).IsEqualTo(string.Empty);
            await Assert.That(Item(written, "Level")).Contains("DisplayName = \"How deep\",")
                .And.Contains("Category = \"Depth\",").And.Contains("Description = \"The level shown\",");
            await Assert.That(Item(written, "Unnamed")).Contains("DisplayName = \"Unnamed\",");
            await Assert.That(Item(written, "Shown")).IsNotEmpty();
            await Assert.That(Item(written, "Width")).Contains("Minimum = 0D,").And.DoesNotContain("Maximum");
            await Assert.That(Item(written, "Share")).Contains("Maximum = 1D,").And.DoesNotContain("Minimum");
            await Assert.That(Item(written, "Price")).DoesNotContain("Minimum").And.DoesNotContain("Maximum");
            await Assert.That(Item(written, "PageID")).Contains("DisplayName = \"Page ID\",");
            await Assert.That(Item(written, "Reader")).Contains("ReadOnlyPropertyEditor<global::Sample.CodeReader>()");
            await Assert.That(Item(written, "Pair")).Contains("ReadOnlyPropertyEditor<");
        }
    }

    /// <summary>Verifies a target held as an interface has the properties of every type in the project with that interface.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TargetHeldAsAnInterface_WritesItsTypes()
    {
        var (written, errors) = Run(Unusual, Given.Replace("Make(Settings", "Make(ISettings", StringComparison.Ordinal));

        await Assert.That(errors).IsEmpty();
        await Assert.That(written).Contains(RegistersSettings);
    }

    /// <summary>Verifies a property the user may not change has nothing that writes it.</summary>
    /// <param name="property">The property.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("Fixed")]
    [Arguments("Uneditable")]
    [Arguments("Once")]
    [Arguments("Own2")]
    public async Task PropertyTheUserMayNotChange_IsNotWritten(string property) =>
        await Assert.That(Item(Run(Settings, Given).Written, property)).Contains($"() => target.@{property}, null, ");

    /// <summary>Verifies members that are no value to edit, or that ask to be hidden, are left out.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HiddenAndOtherMembers_AreLeftOut()
    {
        var (written, _) = Run(Settings, Given);

        foreach (var name in LeftOut)
        {
            await Assert.That(written).DoesNotContain($">(\"{name}\", ");
        }
    }

    /// <summary>Verifies the properties a type takes from its base come first, one declared again is listed once, and a place asked for is kept.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Properties_AreInOrder()
    {
        var (written, _) = Run(Settings, Given);
        var settings = written[written.IndexOf(RegistersSettings, StringComparison.Ordinal)..];
        settings = settings[..settings.IndexOf("]);", StringComparison.Ordinal)];
        var places = new[] { "Title", "FromBase", "Again", "Note", "Own2" }.Select(name => settings.IndexOf($">(\"{name}\", ", StringComparison.Ordinal)).ToArray();

        await Assert.That(places).IsInOrder();
        await Assert.That(places[0]).IsGreaterThan(0);
        await Assert.That(settings.Split(">(\"Again\", ").Length).IsEqualTo(1 + 1);
    }

    /// <summary>Verifies a type derived from the one a grid is given is written too, and an abstract one is not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DerivedTypes_AreWrittenToo()
    {
        var (written, errors) = Run(Settings, Given.Replace("Make(Settings", "Make(Base", StringComparison.Ordinal));

        await Assert.That(errors).IsEmpty();
        await Assert.That(written).Contains("Register<global::Sample.MoreSettings>").And.Contains(RegistersSettings);
        await Assert.That(written).DoesNotContain("Register<global::Sample.Base>");
    }

    /// <summary>Verifies each way of giving a grid its target is found, and each type is written once however often it is given.</summary>
    /// <param name="code">The code that gives it.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("grid.Target = settings; grid.Target = settings;")]
    [Arguments("_ = grid.Target(settings);")]
    [Arguments("_ = new HyperPresentation.Controls.Elements.PropertyGrid { Target = settings };")]
    public async Task EachWayOfGivingATarget_IsFound(string code)
    {
        var (written, errors) = Run(Settings, $$"""
            using HyperPresentation.Controls.Elements;
            namespace Sample;
            public static class Page { public static void Make(PropertyGrid grid, Settings settings) { {{code}} } }
            """);

        await Assert.That(string.Join('\n', errors)).IsEqualTo(string.Empty);
        await Assert.That(written.Split(RegistersSettings).Length).IsEqualTo(1 + 1);
    }

    /// <summary>Verifies something else called a target, and a target nothing is known of, write nothing.</summary>
    /// <param name="code">The code.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("other.Target = settings;")]
    [Arguments("caller.Target(settings);")]
    [Arguments("caller.Target();")]
    [Arguments("caller.Target(settings, 1);")]
    [Arguments("grid.Target = default(System.DayOfWeek);")]
    [Arguments("grid.Target = (System.Action)(() => { });")]
    [Arguments("grid.Target = (object)settings;")]
    [Arguments("grid.Target = null;")]
    [Arguments("grid.Target = \"text\";")]
    [Arguments("grid.Target = new T[0];")]
    [Arguments("grid.Target = new System.Collections.Generic.List<T>();")]
    public async Task OtherTargets_WriteNothing(string code)
    {
        var (written, errors) = Run(Settings, $$"""
            namespace Sample;
            public sealed class Other { public object? Target { get; set; } }
            public sealed class Caller { public void Target(params object[] values) { } }
            public static class Page { public static void Make<T>(HyperPresentation.Controls.Elements.PropertyGrid grid, Other other, Caller caller, Settings settings) { {{code}} } }
            """);

        await Assert.That(errors).IsEmpty();
        await Assert.That(written).IsEmpty();
    }

    /// <summary>Verifies a target a layout binds is written by the layout's own build, whether it is a plain property or an observable.</summary>
    /// <param name="type">The type of the view model's property.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("Settings")]
    [Arguments("System.IObservable<Settings?>")]
    public async Task TargetALayoutBinds_IsWritten(string type)
    {
        const string layout = """{ "type": "PropertyGrid", "name": "grid", "target": { "bind": "Chosen", "mode": "MODE" } }""";
        var mode = type == "Settings" ? "oneTime" : "oneWay";
        var model = $$"""namespace Sample; public sealed class Model { public {{type}} Chosen { get; } = null!; }""";

        var outcome = GeneratorRun.Run(GeneratorRun.Layout(layout.Replace("MODE", mode, StringComparison.Ordinal)), model, Settings);

        await Assert.That(string.Join('\n', outcome.Errors)).IsEqualTo(string.Empty);
        await Assert.That(outcome.GeneratorProblems).IsEmpty();
        await Assert.That(outcome.Generated).Contains(RegistersSettings);
    }

    /// <summary>Verifies an edit elsewhere in the project writes nothing again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnrelatedEdit_WritesNothingAgain()
    {
        var compilation = GeneratorRun.Compile(Settings, Given);
        GeneratorDriver driver = Driver();
        driver = driver.RunGenerators(compilation);

        var unrelated = CSharpSyntaxTree.ParseText("namespace Other; public sealed class Unrelated { }", (CSharpParseOptions)compilation.SyntaxTrees[0].Options);
        driver = driver.RunGenerators(compilation.AddSyntaxTrees(unrelated));
        var run = driver.GetRunResult().Results[0];

        await Assert.That(run.TrackedSteps[Sources].SelectMany(static step => step.Outputs).Select(static output => output.Reason))
            .DoesNotContain(static reason => reason is IncrementalStepRunReason.Modified or IncrementalStepRunReason.New);
    }

    /// <summary>Makes a driver that runs the property generator and keeps its steps.</summary>
    /// <returns>The driver.</returns>
    private static CSharpGeneratorDriver Driver() => CSharpGeneratorDriver.Create(
        [new PropertySourceGenerator().AsSourceGenerator()],
        [],
        new(LanguageVersion.Preview),
        new ProjectProperties([]),
        new(IncrementalGeneratorOutputKind.None, trackIncrementalGeneratorSteps: true));

    /// <summary>Runs the property generator over some code.</summary>
    /// <param name="sources">The C# files.</param>
    /// <returns>What it wrote, and the errors of the code with that in it.</returns>
    private static Outcome Run(params string[] sources)
    {
        var run = Driver().RunGeneratorsAndUpdateCompilation(GeneratorRun.Compile(sources), out var output, out var problems);
        ImmutableArray<Diagnostic> all = [.. problems, .. output.GetDiagnostics()];
        return new(
            string.Concat(run.GetRunResult().GeneratedTrees.Select(static tree => tree.ToString())),
            [.. all.Where(static problem => problem.Severity == DiagnosticSeverity.Error).Select(static problem => problem.ToString())]);
    }

    /// <summary>Gets the code written for one property.</summary>
    /// <param name="written">Everything written.</param>
    /// <param name="property">The property's name.</param>
    /// <returns>Its item, or empty when there is none.</returns>
    private static string Item(string written, string property)
    {
        var start = written.IndexOf($">(\"{property}\", ", StringComparison.Ordinal);
        return start < 0 ? string.Empty : written[start..written.IndexOf("},", start, StringComparison.Ordinal)];
    }

    /// <summary>What a run wrote.</summary>
    /// <param name="Written">The source.</param>
    /// <param name="Errors">The compiler's errors.</param>
    private sealed record Outcome(string Written, IReadOnlyList<string> Errors);
}
