// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

extern alias EndPointGenerator;

using CsCheck;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Emitter = EndPointGenerator::HyperPresentation.Icons.Generator.IconEmitter;
using Target = EndPointGenerator::HyperPresentation.Controls.Icons.BakeTarget;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks the C# the generator writes: the registration of a screen, and the literals that carry names.</summary>
public sealed class IconEmitterTests
{
    /// <summary>The screen the tests write registrations for.</summary>
    private const string HubScreen = "Sample.HubView";

    /// <summary>Verifies the registration of a screen with a namespace, and one without: names and identities only, in the screen's own assembly.</summary>
    /// <param name="screen">The screen's class.</param>
    /// <param name="space">Whether the registration is inside a namespace.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("Sample.HubView", true)]
    [Arguments("HubView", false)]
    public async Task Screen_IsWrittenInItsNamespace(string screen, bool space)
    {
        var needs = new EndPointGenerator::HyperPresentation.Icons.Generator.Needed[] { new("mark", "00ff", Nowhere()), new("save", "0100", Nowhere()) };

        var source = Emitter.Screen(screen, Target.Metal, needs);

        await Assert.That(source.Contains("namespace Sample", StringComparison.Ordinal)).IsEqualTo(space);
        await Assert.That(source).Contains("partial class HubView");
        await Assert.That(source).Contains("BakeTarget.Metal");
        await Assert.That(source).Contains("\"mark\",");
        await Assert.That(source).Contains("\"00ff\",");
        await Assert.That(source).Contains("\"0100\",");
        await Assert.That(source).Contains("BakedResources.Source(typeof(HubView).Assembly");
        await Assert.That(CSharpSyntaxTree.ParseText(source).GetDiagnostics()).IsEmpty();
    }

    /// <summary>Verifies that the tones of icons are written with the bake, once, together with the other formats, and that a screen with no tones writes none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Screen_WritesTheTonesOnceBesideTheOtherFormats()
    {
        var toned = new EndPointGenerator::HyperPresentation.Icons.Generator.Needed[] { new("mark", "00ff", Nowhere()) { Tone = "green" }, new("save", "0100", Nowhere()) };
        var bare = new EndPointGenerator::HyperPresentation.Icons.Generator.Needed[] { new("mark", "00ff", Nowhere()) };
        var formats = new EndPointGenerator::HyperPresentation.Icons.Generator.BakedFormat[] { new(Target.Metal, toned), new(Target.Vulkan, toned) };

        var one = Emitter.Screen(HubScreen, Target.Metal, toned);
        var several = Emitter.Screen(HubScreen, formats);
        var none = Emitter.Screen(HubScreen, Target.Metal, bare);

        await Assert.That(one).Contains("Tones = new string[]");
        await Assert.That(one).Contains("\"green\",");
        await Assert.That(several).Contains("OtherFormats = new");
        await Assert.That(several.Split("Tones = new string[]").Length).IsEqualTo(1 + 1 + 1);
        await Assert.That(none.Contains("Tones", StringComparison.Ordinal)).IsFalse();
        await Assert.That(none.Contains("OtherFormats", StringComparison.Ordinal)).IsFalse();
        await Assert.That(CSharpSyntaxTree.ParseText(one).GetDiagnostics()).IsEmpty();
        await Assert.That(CSharpSyntaxTree.ParseText(several).GetDiagnostics()).IsEmpty();
        await Assert.That(CSharpSyntaxTree.ParseText(none).GetDiagnostics()).IsEmpty();
    }

    /// <summary>
    /// Verifies the marks of a registration: the method it writes says a generator wrote it, with the name and version of the generator's
    /// assembly, and is left out of code coverage, while the class, which has a hand-written part, carries no attribute.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Screen_MarksTheMethodAndNotTheClass()
    {
        var source = Emitter.Screen(HubScreen, Target.Vulkan, []);
        var root = await CSharpSyntaxTree.ParseText(source).GetRootAsync();
        var type = root.DescendantNodes().OfType<ClassDeclarationSyntax>().Single();
        var method = root.DescendantNodes().OfType<MethodDeclarationSyntax>().Single();
        var generator = typeof(Emitter).Assembly.GetName();

        var attributes = method.AttributeLists.SelectMany(static list => list.Attributes).Select(static attribute => attribute.ToString()).ToList();

        await Assert.That(type.AttributeLists).IsEmpty();
        await Assert.That(attributes).IsEquivalentTo(
        [
            $"global::System.CodeDom.Compiler.GeneratedCode(\"{generator.Name}\", \"{generator.Version}\")",
            "global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage",
        ]);
        await Assert.That(source).StartsWith("// <auto-generated/>");
    }

    /// <summary>Verifies the escapes of a literal.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Literal_EscapesWhatNeedsIt()
    {
        await Assert.That(Emitter.Literal("a\"b\\c")).IsEqualTo("\"a\\\"b\\\\c\"");
        await Assert.That(Emitter.Literal("\u0001x\né")).IsEqualTo("\"\\u0001x\\u000a\\u00e9\"");
        await Assert.That(Emitter.Literal(string.Empty)).IsEqualTo("\"\"");
    }

    /// <summary>Fuzzes literals: any text, written as a literal and read by the compiler, is the text.</summary>
    [Test]
    [Category("Fuzz")]
    public void Literal_AnyText_IsReadBackByTheCompiler() =>
        Gen.String.Sample(
            static text =>
            {
                var parsed = (LiteralExpressionSyntax)SyntaxFactory.ParseExpression(Emitter.Literal(text));
                if (parsed.Token.ValueText != text)
                {
                    throw new InvalidOperationException("The literal is not the text.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes the registration: any names and identities give a registration that parses and lists each once, in order.</summary>
    [Test]
    [Category("Fuzz")]
    public void Screen_AnyNames_ParsesAndListsEach() =>
        Gen.String[0, 8].Array[0, 4].Sample(
            static names =>
            {
                var needs = names.Select(static name => new EndPointGenerator::HyperPresentation.Icons.Generator.Needed(name, "00ff", Nowhere())).ToArray();
                var source = Emitter.Screen("Sample.HubView", Target.Vulkan, needs);
                var tree = CSharpSyntaxTree.ParseText(source);
                var listed = tree.GetRoot().DescendantNodes().OfType<LiteralExpressionSyntax>().Count(static literal => literal.Token.ValueText == "00ff");
                if (tree.GetDiagnostics().Any() || listed != names.Length)
                {
                    throw new InvalidOperationException("The registration is not what the needs say.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Makes a place that stands for none.</summary>
    /// <returns>The place.</returns>
    private static EndPointGenerator::HyperPresentation.Icons.Generator.Place Nowhere() => new(string.Empty, 0, 0, 0, 0, 0, 0);
}
