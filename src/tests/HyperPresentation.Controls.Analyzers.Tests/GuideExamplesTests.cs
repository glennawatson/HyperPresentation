// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Analyzers.Tests;

/// <summary>Builds the examples of each guide as one project, so a guide never shows what the build refuses.</summary>
public sealed class GuideExamplesTests
{
    /// <summary>What a project with implicit usings starts with, the app class the build writes, and the shape of ReactiveUI's interactions.</summary>
    private const string Setting = """
        global using System;
        global using System.Collections.Generic;
        global using System.IO;
        global using System.Linq;
        global using System.Threading;
        global using System.Threading.Tasks;

        namespace ReactiveUI
        {
            public sealed class InteractionContext<TIn, TOut>
            {
                public TIn Input { get; } = default!;
                public void SetOutput(TOut output) { }
            }

            public sealed class Interaction<TIn, TOut>
            {
                public IDisposable RegisterHandler<T>(Func<InteractionContext<TIn, TOut>, IObservable<T>> handler) => null!;
                public Task<TOut> Handle(TIn input) => null!;
            }
        }

        namespace Acme
        {
            public interface ISearchHistory;
        }

        namespace Guide
        {
            public static class App
            {
                public static HyperPresentation.Controls.Theming.ThemeSet Themes { get; } = null!;
            }
        }
        """;

    /// <summary>What the first example of the window events guide opens, for the examples after it.</summary>
    private const string WindowUsings = "global using HyperPresentation.Windowing.Windows; global using ReactiveUI.Primitives;";

    /// <summary>What the guides about properties leave to the reader.</summary>
    private const string PropertyParts = """
        global using System.ComponentModel;
        global using System.ComponentModel.DataAnnotations;
        global using HyperPresentation.Controls.Elements;
        global using HyperPresentation.Controls.PropertyEditing;
        global using ReactiveUI.Primitives;
        global using Guide;
        global using Reader;

        namespace Reader { }

        namespace Guide
        {
            public sealed record Colour(string Name);

            public sealed class Player { public double Level { get; set; } }

            public sealed class Device
            {
                public string Name { get; set; } = string.Empty;

                public int Port { get; set; }
            }

            public sealed class ColourEditor : IPropertyEditor<Colour>
            {
                public IElement Create(PropertySlot<Colour> slot) => new Label();
            }

            internal class PropertyPieces
            {
                protected static readonly Slider volume = new();

                protected static readonly Player player = new();

                protected static readonly PropertyGrid grid = new();

                protected static readonly object settings = new();
            }
        }
        """;

    /// <summary>The method another generator writes, which draws a layout's icons from files these tests do not have.</summary>
    private const string BakedIcons = "'BakedIcons'";

    /// <summary>What the automation guide takes from the platform project its reader references: the method that opens a real window.</summary>
    private const string AutomationPlatform = """
        namespace HyperPresentation.Platform
        {
            public static class PlatformHost
            {
                public static HyperPresentation.Windowing.Windows.AccessibleWindow OpenWindow(
                    string applicationId,
                    HyperPresentation.Windowing.Rendering.RenderBackendPreference preference,
                    Microsoft.Extensions.Logging.ILogger logger) => null!;
            }
        }

        namespace Guide
        {
            public sealed class MailApp
            {
                public HyperPresentation.Controls.Hosting.UiWindow Open(HyperPresentation.Windowing.Windows.AccessibleWindow? platformWindow) => null!;
            }
        }
        """;

    /// <summary>The line that opens a block of JSON.</summary>
    private const string JsonFence = "```json";

    /// <summary>The line that opens a block of C#.</summary>
    private const string CodeFence = "```csharp";

    /// <summary>The line that closes a block.</summary>
    private const string EndFence = "```";

    /// <summary>Verifies every layout and class of a guide builds, with nothing reported.</summary>
    /// <param name="guide">The guide's file.</param>
    /// <param name="model">The view model the guide's pieces of a method call <c>model</c>.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("theming.md", "Notes.NoteBarModel")]
    [Arguments("menus-and-tool-bars.md", "Paint.MainModel")]
    [Arguments("messages-and-dialogs.md", "Letters.LetterModel")]
    [Arguments("forms.md", "Mail.AccountModel")]
    [Arguments("lists-and-data.md", "Music.SongsModel")]
    [Arguments("custom-controls.md", "object")]
    public async Task Examples_Build(string guide, string model)
    {
        var lines = await File.ReadAllLinesAsync(Repository.Find(Path.Combine("docs", guide)));
        var layouts = ImmutableArray.CreateBuilder<AdditionalText>();
        foreach (var block in Blocks(lines, JsonFence))
        {
            if (block.Contains("\"root\":", StringComparison.Ordinal))
            {
                layouts.Add(new LayoutText($"/guide/Example{layouts.Count}.ui.json", block));
            }
        }

        // A block without a namespace is a piece of a method, so each goes in a method of its own.
        List<string> sources = [Setting];
        foreach (var block in Blocks(lines, CodeFence))
        {
            sources.Add(block.Contains("namespace ", StringComparison.Ordinal) ? block : Method(sources.Count, model, block));
        }

        var outcome = await AnalyzerRun.RunFiles(layouts.ToImmutable(), new([]), [.. sources]);

        await Assert.That(layouts.Count).IsGreaterThan(0);
        await Assert.That(outcome.Problems.Select(static problem => problem.ToString())).IsEmpty();
        await Assert.That(outcome.Errors.Where(static error => !error.Contains(BakedIcons, StringComparison.Ordinal))).IsEmpty();
    }

    /// <summary>Verifies the examples of the window events guide build, with the methods they leave to the reader.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WindowEventExamples_Build()
    {
        var lines = await File.ReadAllLinesAsync(Repository.Find(Path.Combine("docs", "window-events.md")));
        List<string> sources = [Setting, WindowUsings];
        foreach (var block in Blocks(lines, CodeFence))
        {
            sources.Add(WindowMethod(sources.Count, block));
        }

        var outcome = await AnalyzerRun.RunFiles([], new([]), [.. sources]);

        await Assert.That(outcome.Errors).IsEmpty();
    }

    /// <summary>Verifies the examples of the guides about properties and generated code build, with what they leave to the reader.</summary>
    /// <param name="guide">The guide's file.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("source-generator.md")]
    [Arguments("property-changes.md")]
    [Arguments("property-grid.md")]
    public async Task PropertyExamples_Build(string guide)
    {
        var lines = await File.ReadAllLinesAsync(Repository.Find(Path.Combine("docs", guide)));
        List<string> sources = [Setting, PropertyParts];
        foreach (var block in Blocks(lines, CodeFence))
        {
            sources.Add(block.Contains("namespace ", StringComparison.Ordinal) ? block : PropertyPiece(sources.Count, block));
        }

        var outcome = await AnalyzerRun.RunFiles([], new([]), [.. sources]);

        await Assert.That(outcome.Errors).IsEmpty();
    }

    /// <summary>Verifies the examples of the automation guide build: a whole test class as it is, and steps in a method that has a page.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AutomationExamples_Build()
    {
        var lines = await File.ReadAllLinesAsync(Repository.Find(Path.Combine("docs", "automation.md")));
        List<string> sources = [Setting, "global using TUnit.Core;", AutomationPlatform];
        foreach (var block in Blocks(lines, CodeFence))
        {
            sources.Add(block.Contains("class ", StringComparison.Ordinal) ? block : AutomationSteps(sources.Count, block));
        }

        var outcome = await AnalyzerRun.RunFiles([], new([]), [.. sources]);

        await Assert.That(sources.Count).IsGreaterThan(1 + 1);
        await Assert.That(outcome.Errors).IsEmpty();
    }

    /// <summary>Puts steps of the automation guide in a method that has the page and the token they name.</summary>
    /// <param name="number">The place of the piece in its page.</param>
    /// <param name="block">The steps.</param>
    /// <returns>The source.</returns>
    private static string AutomationSteps(int number, string block) =>
        $$"""
        using HyperPresentation.Automation;
        using HyperPresentation.Controls.Elements;
        using HyperPresentation.Controls.Hosting;
        using HyperPresentation.Core.Accessibility;
        using HyperPresentation.Platform;
        using HyperPresentation.Windowing.Rendering;
        using HyperPresentation.Windowing.Windows;
        using Microsoft.Extensions.Logging.Abstractions;

        namespace Guide;

        internal static class AutomationPiece{{number}}
        {
            internal static async Task Run(UiPage page, CancellationToken cancellationToken)
            {
        {{block}}
            }
        }
        """;

    /// <summary>Puts a piece of a guide about properties in a class: a member as it is, and statements in a method.</summary>
    /// <param name="number">The place of the piece in its page.</param>
    /// <param name="block">The piece.</param>
    /// <returns>The source.</returns>
    private static string PropertyPiece(int number, string block)
    {
        var lines = block.Split('\n');
        var code = string.Join('\n', lines.Where(static line => !IsDirective(line)));
        var members = code.StartsWith('[') ? code : $"public static void Run() {{ {code} }}";
        return $$"""
            {{string.Join('\n', lines.Where(IsDirective))}}

            internal sealed class Piece{{number}} : Guide.PropertyPieces
            {
            {{members}}
            }
            """;
    }

    /// <summary>Gets whether a line brings in a namespace.</summary>
    /// <param name="line">The line.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private static bool IsDirective(string line) => line.StartsWith("using ", StringComparison.Ordinal) && !line.StartsWith("using var", StringComparison.Ordinal);

    /// <summary>Puts a piece of the window events guide in a method, with its using directives above.</summary>
    /// <param name="number">The place of the piece in its page.</param>
    /// <param name="block">The piece.</param>
    /// <returns>The source.</returns>
    private static string WindowMethod(int number, string block)
    {
        var start = Math.Max(block.IndexOf("using var", StringComparison.Ordinal), 0);
        return $$"""
            using HyperPresentation.Controls.Hosting;
            using HyperPresentation.Windowing.Rendering;
            {{block[..start]}}
            namespace Guide;

            internal sealed record Document{{number}}(bool HasChanges);

            internal static class WindowPiece{{number}}
            {
                internal static void Run(IPlatformWindow window, UiWindow ui, HyperPresentation.Controls.Elements.ElementHost host, Document{{number}} document)
                {
            {{block[start..]}}
                }

                private static void Draw(IPlatformWindow window) { }

                private static void Arrange(SurfaceSize size) { }
            }
            """;
    }

    /// <summary>Puts a piece of a method in a method that has what the guides name.</summary>
    /// <param name="number">The place of the piece in its page.</param>
    /// <param name="model">The type of the view model.</param>
    /// <param name="block">The piece.</param>
    /// <returns>The source.</returns>
    private static string Method(int number, string model, string block) =>
        $$"""
        using HyperCodecs.Imaging;
        using HyperPresentation.Controls.Binding;
        using HyperPresentation.Controls.Elements;
        using HyperPresentation.Controls.Hosting;
        using HyperPresentation.Controls.Painting;
        using HyperPresentation.Controls.Theming;
        using HyperPresentation.Windowing.Windows;
        using ReactiveUI.Primitives;
        using ReactiveUI.Primitives.Signals;

        namespace Guide;

        internal static class Piece{{number}}
        {
            internal static void Run(UiWindow window, {{model}} model, Action<Exception> onError, List<IDisposable> bindings)
            {
        {{block}}
            }

            private static void Quit(MessageResult answer) { }
        }
        """;

    /// <summary>Gets the blocks of one language in a page.</summary>
    /// <param name="lines">The page.</param>
    /// <param name="fence">The line that opens a block of the language.</param>
    /// <returns>The text of each block.</returns>
    private static List<string> Blocks(string[] lines, string fence)
    {
        var blocks = new List<string>();
        for (var start = Array.IndexOf(lines, fence); start >= 0; start = Array.IndexOf(lines, fence, start + 1))
        {
            var end = Array.IndexOf(lines, EndFence, start);
            blocks.Add(string.Join('\n', lines[(start + 1)..end]));
        }

        return blocks;
    }
}
