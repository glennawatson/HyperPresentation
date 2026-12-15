// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using CsCheck;
using HyperPresentation.Testing;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Fuzzes which view shows a content view's value, over any set of layouts.</summary>
public sealed class ViewChoiceFuzzTests
{
    /// <summary>The most layouts beside the root's.</summary>
    private const int MostViews = 4;

    /// <summary>The view models and the command the root's buttons run.</summary>
    private const string Models = """
        namespace Sample;

        public class Base : System.ComponentModel.INotifyPropertyChanged
        {
            public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
        }

        public sealed class Derived : Base { }

        public sealed class Other { }

        public sealed class Hub
        {
            public Base Parent { get; } = new Derived();
            public Derived Child { get; } = new();
            public Other Alone { get; } = new();
            public string Title { get; set; } = "";
        }
        """;

    /// <summary>Gets the view models a layout can bind.</summary>
    private static string[] ViewModels { get; } = ["Sample.Base", "Sample.Derived", "Sample.Other"];

    /// <summary>Gets the members of the root's view model a content view can show.</summary>
    private static string[] Shown { get; } = ["Parent", "Child", "Alone"];

    /// <summary>Gets what a button's click signal can hold.</summary>
    private static string[] Signals { get; } = ["""{ "bind": "Title" }""", """{ "command": "Title" }""", """{ "other": 1 }"""];

    /// <summary>Verifies that any set of views either shows a value or is reported, and the generator itself never fails.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyViews_ShowAValueOrAreReported()
    {
        var checkedCases = 0;
        var views = Gen.Int[0, ViewModels.Length - 1].Array[0, MostViews];
        await Gen.Select(views, Gen.Int[0, Shown.Length - 1], Gen.Int[0, Signals.Length - 1]).SampleAsync(
            async (models, shown, signal) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var files = ImmutableArray.CreateBuilder<AdditionalText>(models.Length + 1);
                var root = $$"""
                    { "class": "Sample.HubView", "viewModel": "Sample.Hub", "root": { "type": "Column", "children": [
                      { "type": "Column", "contentView": "{{Shown[shown]}}" }, { "type": "Button", "clicked": {{Signals[signal]}} } ] } }
                    """;
                files.Add(new LayoutText("/project/Views/Hub.ui.json", root));
                for (var i = 0; i < models.Length; i++)
                {
                    var view = $$"""{ "class": "Sample.View{{i}}", "viewModel": "{{ViewModels[models[i]]}}", "root": { "type": "Column" } }""";
                    files.Add(new LayoutText($"/project/Views/View{i}.ui.json", view));
                }

                var outcome = await GeneratorRun.RunFiles(files.ToImmutable(), Models);
                return outcome.GeneratorProblems.IsEmpty;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }
}
