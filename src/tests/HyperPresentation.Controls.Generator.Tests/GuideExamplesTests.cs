// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator.Tests;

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

    /// <summary>The method another generator writes, which draws a layout's icons from files these tests do not have.</summary>
    private const string BakedIcons = "BakedIcons()";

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

        var outcome = await GeneratorRun.RunFiles(layouts.ToImmutable(), new([]), [.. sources]);

        await Assert.That(layouts.Count).IsGreaterThan(0);
        await Assert.That(outcome.Problems.Select(static problem => problem.ToString())).IsEmpty();
        await Assert.That(outcome.Errors.Where(static error => !error.Contains(BakedIcons, StringComparison.Ordinal))).IsEmpty();
    }

    /// <summary>Puts a piece of a method in a method that has what the guides name.</summary>
    /// <param name="number">The place of the piece in its page.</param>
    /// <param name="model">The type of the view model.</param>
    /// <param name="block">The piece.</param>
    /// <returns>The source.</returns>
    private static string Method(int number, string model, string block) =>
        $$"""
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
