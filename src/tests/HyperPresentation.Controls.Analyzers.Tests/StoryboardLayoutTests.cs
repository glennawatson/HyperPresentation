// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Generator;

namespace HyperPresentation.Controls.Analyzers.Tests;

/// <summary>Reads the storyboards of a layout: what they become in C#, and how each mistake in one is reported.</summary>
public sealed class StoryboardLayoutTests
{
    /// <summary>The rule for a value that does not fit.</summary>
    private const string WrongValue = "HUI005";

    /// <summary>A storyboard with every member.</summary>
    private const string Whole = """
        "reveal": {
          "tracks": [
            { "element": "banner", "property": "opacity", "from": 0, "to": 1, "duration": 200, "delay": 50, "easing": "inOut" },
            { "element": "level", "property": "value", "to": 0.5 },
            { "element": "count", "property": "columns", "to": 12 }
          ],
          "repeats": 0, "autoReverse": true, "startsShown": true, "startsWhen": { "bind": "Presenting" }
        }
        """;

    /// <summary>Verifies a storyboard with every member compiles to a named property, and starts as the layout and the view model ask.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Storyboard_Compiles()
    {
        var outcome = await AnalyzerRun.RunHub(With($$"""{ {{Whole}}, "leave": { "tracks": [ { "element": "banner", "property": "offsetY", "to": -40 } ] } }"""));

        await Assert.That(outcome.Ids).IsEmpty();
        await Assert.That(outcome.Errors).IsEmpty();
        await Assert.That(outcome.Generated).Contains("Storyboard Reveal");
        await Assert.That(outcome.Generated).Contains("Storyboard Leave");
        await Assert.That(outcome.Generated).Contains("AnimatedProperties.Opacity, 1) { From = 0, Duration = global::System.TimeSpan.FromMilliseconds(200)");
        await Assert.That(outcome.Generated).Contains("{ Repeats = 0, AutoReverse = true }");
        await Assert.That(outcome.Generated).Contains("_storyboard0.Start();");
        await Assert.That(outcome.Generated).DoesNotContain("_storyboard1.Start();");
        await Assert.That(outcome.Generated).Contains("StoryboardStarts.Follow(_storyboard0!, ");
    }

    /// <summary>Verifies a property of fewer digits than a storyboard counts in is given the value as its own type.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SingleProperty_IsMoved()
    {
        const string Layout = """
            { "class": "Sample.SheetsView", "root": { "type": "SheetView", "name": "sheets" },
              "storyboards": { "grow": { "tracks": [ { "element": "sheets", "property": "fallbackScale", "to": 2 } ] } } }
            """;

        var outcome = await AnalyzerRun.Run(Layout, BindingSamples.Models);

        await Assert.That(outcome.Ids).IsEmpty();
        await Assert.That(outcome.Errors).IsEmpty();
        await Assert.That(outcome.Generated).Contains(".FallbackScale = (float)value");
    }

    /// <summary>Verifies a mistake in a storyboard is reported by its rule.</summary>
    /// <param name="storyboards">The storyboards.</param>
    /// <param name="rule">The rule expected.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("[]", WrongValue)]
    [Arguments("""{ "reveal": 3 }""", WrongValue)]
    [Arguments("""{ "reveal": { "tracks": 3 } }""", WrongValue)]
    [Arguments("""{ "reveal": { "tracks": [] } }""", WrongValue)]
    [Arguments("""{ "reveal": { "tracks": [ 3 ] } }""", WrongValue)]
    [Arguments("""{ "reveal": { "tracks": [ { "element": "banner", "property": "opacity" } ] } }""", WrongValue)]
    [Arguments("""{ "reveal": { "tracks": [ { "element": "nobody", "property": "opacity", "to": 1 } ] } }""", WrongValue)]
    [Arguments("""{ "reveal": { "tracks": [ { "element": "banner", "property": "text", "to": 1 } ] } }""", WrongValue)]
    [Arguments("""{ "reveal": { "tracks": [ { "element": "banner", "property": "bounds", "to": 1 } ] } }""", WrongValue)]
    [Arguments("""{ "reveal": { "tracks": [ { "element": "banner", "property": "opacity", "to": 1, "from": "x" } ] } }""", WrongValue)]
    [Arguments("""{ "reveal": { "tracks": [ { "element": "banner", "property": "opacity", "to": 1, "duration": -5 } ] } }""", WrongValue)]
    [Arguments("""{ "reveal": { "tracks": [ { "element": "banner", "property": "opacity", "to": 1, "easing": "bounce" } ] } }""", WrongValue)]
    [Arguments("""{ "reveal": { "tracks": [ { "element": "banner", "property": "opacity", "to": 1 } ], "repeats": 1.5 } }""", WrongValue)]
    [Arguments("""{ "reveal": { "tracks": [ { "element": "banner", "property": "opacity", "to": 1 } ], "autoReverse": "yes" } }""", WrongValue)]
    [Arguments("""{ "reveal": { "tracks": [ { "element": "banner", "property": "opacity", "to": 1 } ], "startsWhen": true } }""", WrongValue)]
    [Arguments("""{ "reveal": { "tracks": [ { "element": "banner", "property": "opacity", "to": 1 } ], "startsWhen": { "bind": "Missing" } } }""", "HUI009")]
    [Arguments("""{ "reveal": { "tracks": [ { "element": "banner", "property": "opacity", "to": 1 } ], "startsWhen": { "bind": "Index" } } }""", "HUI010")]
    [Arguments("""{ "reveal": { "tracks": [ { "element": "banner", "property": "opacity", "to": 1, "speed": 2 } ] } }""", "HUI021")]
    [Arguments("""{ "reveal": { "tracks": [ { "element": "banner", "property": "opacity", "to": 1 } ], "loop": true } }""", "HUI021")]
    [Arguments("""{ "re veal": { "tracks": [ { "element": "banner", "property": "opacity", "to": 1 } ] } }""", "HUI007")]
    [Arguments("""{ "banner": { "tracks": [ { "element": "banner", "property": "opacity", "to": 1 } ] } }""", "HUI006")]
    public async Task Mistake_IsReported(string storyboards, string rule)
    {
        var outcome = await AnalyzerRun.RunHub(With(storyboards));

        await Assert.That(outcome.Ids).Contains(rule);
    }

    /// <summary>Verifies storyboards must come after the elements they name, and one a view model starts needs a view model.</summary>
    /// <param name="layout">The layout.</param>
    /// <param name="rule">The rule expected.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("""{ "class": "Sample.Bare", "storyboards": { }, "root": { "type": "Column" } }""", "HUI028")]
    [Arguments(
        """
        { "class": "Sample.Bare", "root": { "type": "Label", "name": "words" },
          "storyboards": { "go": { "tracks": [ { "element": "words", "property": "grow", "to": 1 } ], "startsWhen": { "bind": "Ready" } } } }
        """,
        "HUI014")]
    [Arguments("""{ "class": "Not a class", "root": { "type": "Column" }, "storyboards": { } }""", "HUI002")]
    public async Task MisplacedStoryboards_AreReported(string layout, string rule)
    {
        var outcome = await AnalyzerRun.Run(layout, BindingSamples.Models);

        await Assert.That(outcome.Ids).Contains(rule);
    }

    /// <summary>Verifies a layout whose storyboard changed is written again, and one read twice is not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ChangedStoryboard_IsSeen()
    {
        var symbols = KnownSymbols.From(GeneratorRun.Compile(BindingSamples.Models));
        var slow = new LayoutFile("/project/Views/Slow.ui.json", Moving("300"));
        var quick = new LayoutFile("/project/Views/Slow.ui.json", Moving("100"));

        var first = LayoutReader.Read(slow, symbols, [], string.Empty, CancellationToken.None);
        var second = LayoutReader.Read(slow, symbols, [], string.Empty, CancellationToken.None);
        var other = LayoutReader.Read(quick, symbols, [], string.Empty, CancellationToken.None);

        await Assert.That(first.Spec).IsNotNull();
        await Assert.That(first).IsEqualTo(second);
        await Assert.That(other).IsNotEqualTo(first);
    }

    /// <summary>Makes a layout with one storyboard.</summary>
    /// <param name="duration">The time it takes.</param>
    /// <returns>The layout.</returns>
    private static string Moving(string duration) =>
        $$"""
        { "class": "Sample.SlowView", "root": { "type": "Label", "name": "words" },
          "storyboards": { "go": { "tracks": [ { "element": "words", "property": "opacity", "to": 0, "duration": {{duration}} } ] } } }
        """;

    /// <summary>Makes the hub's layout with storyboards after its root.</summary>
    /// <param name="storyboards">The storyboards.</param>
    /// <returns>The layout.</returns>
    private static string With(string storyboards) =>
        $$"""
        { "class": "Sample.HubView", "viewModel": "Sample.Hub",
          "root": { "type": "Column", "children": [
            { "type": "Label", "name": "banner", "text": "New" },
            { "type": "Meter", "name": "level" },
            { "type": "TextField", "name": "count" }
          ] },
          "storyboards": {{storyboards}} }
        """;
}
