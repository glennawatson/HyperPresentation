// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks a layout's icons: the <c>icons</c> member, an element's <c>iconSource</c>, and the mistakes in them.</summary>
public sealed class IconLayoutTests
{
    /// <summary>The marker the layout text puts its icons before.</summary>
    private const string RootMember = "\"root\"";

    /// <summary>A root element with nothing in it.</summary>
    private const string EmptyColumn = """{ "type": "Column" }""";

    /// <summary>The compiler's error for a partial method that no end point generator gave a body.</summary>
    private const string NoBakedIcons = "CS8795";

    /// <summary>Verifies that a layout's icons make the class declare its baked screen, which only an end point generator can complete.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Icons_MakeTheClassDeclareItsBakedScreen()
    {
        var outcome = await BindingSamples.Run(WithIcons(
            """
            "icons": {
              "save": { "file": "Icons/save.svg" },
              "open": { "file": "Icons/open.png", "kind": "bitmap", "tint": true, "sizes": [16, 32] },
              "mark": { "file": "Icons/mark.bin", "kind": "auto" }
            }
            """,
            """{ "type": "Column", "children": [ { "type": "ToolButton", "iconName": "save" } ] }"""));

        await Assert.That(outcome.Ids).IsEmpty();
        await Assert.That(outcome.Generated).Contains("private static partial global::HyperPresentation.Controls.Icons.BakedScreen BakedIcons();");
        await Assert.That(outcome.Generated).Contains(".ElementState.Screen = BakedIcons();");
        await Assert.That(outcome.Generated).Contains("IconName = \"save\"");
        await Assert.That(OtherErrors(outcome)).IsEmpty();
        await Assert.That(outcome.Errors.Count(static error => error.Contains(NoBakedIcons, StringComparison.Ordinal))).IsEqualTo(1);
    }

    /// <summary>Verifies that a layout without icons declares no baked screen, so it needs no end point generator.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WithoutIcons_DeclaresNoBakedScreen()
    {
        var outcome = await BindingSamples.Run(BindingSamples.Hub(EmptyColumn, "[]"));

        await Assert.That(outcome.Generated).DoesNotContain("BakedIcons");
        await Assert.That(outcome.Errors).IsEmpty();
    }

    /// <summary>Verifies that an icon can give an end point or back end its own file, kind, tint or sizes, which the end point's icon generator reads.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IconWithPlatforms_IsAccepted()
    {
        var outcome = await BindingSamples.Run(WithIcons(
            """
            "icons": {
              "mark": { "file": "mark.svg", "tone": "danger", "platforms": { "Windows": { "file": "mark-windows.svg", "sizes": [24] }, "Cpu": { "tint": false } } }
            }
            """,
            """{ "type": "Column", "children": [ { "type": "ToolButton", "iconName": "mark" } ] }"""));

        await Assert.That(outcome.Ids).IsEmpty();
        await Assert.That(OtherErrors(outcome)).IsEmpty();
        await Assert.That(outcome.Generated).Contains("BakedIcons();");
    }

    /// <summary>Verifies that an element's own icon is declared inline and the element shows it by a name made for it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task InlineIcon_IsNamedForTheElement()
    {
        var outcome = await BindingSamples.Run(BindingSamples.Hub(
            """
            { "type": "Column", "children": [
              { "type": "Button", "text": "Go", "iconSource": { "file": "Icons/go.svg" } },
              { "type": "MenuButton", "text": "More", "iconSource": { "file": "more.png", "tint": false } }
            ] }
            """,
            "[]"));

        await Assert.That(outcome.Ids).IsEmpty();
        await Assert.That(OtherErrors(outcome)).IsEmpty();
        await Assert.That(outcome.Generated).Contains("BakedIcons();");
        await Assert.That(outcome.Generated.Split("IconName = \"\\u0001Sample.HubView:").Length).IsEqualTo(1 + 1 + 1);
    }

    /// <summary>Verifies that an element's inline icon in a screen without a namespace is named for the screen's class alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task InlineIcon_InAScreenWithoutANamespace_IsNamedForTheClass()
    {
        var outcome = await GeneratorRun.Run("""{ "class": "BareView", "root": { "type": "Button", "text": "Go", "iconSource": { "file": "go.svg" } } }""", GeneratorRun.Model);

        await Assert.That(outcome.Ids).IsEmpty();
        await Assert.That(outcome.Generated).Contains("IconName = \"\\u0001BareView:");
    }

    /// <summary>Verifies that mistakes in an icon are reported by their rules.</summary>
    /// <param name="icons">The <c>icons</c> member's value.</param>
    /// <param name="rule">The rule expected.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("[]", "HUI005")]
    [Arguments("""{ "a": 1 }""", "HUI005")]
    [Arguments("""{ "": { "file": "a.svg" } }""", "HUI005")]
    [Arguments("""{ "a": { "file": "a.svg" }, "a": { "file": "b.svg" } }""", "HUI005")]
    [Arguments("{ \"\\u0001x\": { \"file\": \"a.svg\" } }", "HUI005")]
    [Arguments("""{ "a": { } }""", "HUI005")]
    [Arguments("""{ "a": { "file": "a.svg", "file": "b.svg" } }""", "HUI005")]
    [Arguments("""{ "a": { "file": 1 } }""", "HUI005")]
    [Arguments("""{ "a": { "file": "" } }""", "HUI005")]
    [Arguments("""{ "a": { "file": "a.svg", "kind": "gif" } }""", "HUI005")]
    [Arguments("""{ "a": { "file": "a.svg", "kind": 3 } }""", "HUI005")]
    [Arguments("""{ "a": { "file": "a.svg", "tint": "yes" } }""", "HUI005")]
    [Arguments("""{ "a": { "file": "a.svg", "tone": 3 } }""", "HUI005")]
    [Arguments("""{ "a": { "file": "a.svg", "tone": "" } }""", "HUI005")]
    [Arguments("""{ "a": { "file": "a.svg", "sizes": 16 } }""", "HUI005")]
    [Arguments("""{ "a": { "file": "a.svg", "platforms": [] } }""", "HUI005")]
    [Arguments("""{ "a": { "file": "a.svg", "platforms": "Windows" } }""", "HUI005")]
    [Arguments("""{ "a": { "file": "a.svg", "colour": "red" } }""", "HUI021")]
    [Arguments("""{ "a": { "resource": "a.svg" } }""", "HUI021")]
    [Arguments("""{ "a": { "bind": "Picture" } }""", "HUI021")]
    public async Task IconMistake_IsReported(string icons, string rule)
    {
        var outcome = await BindingSamples.Run(WithIcons($"\"icons\": {icons}", EmptyColumn));

        await Assert.That(outcome.Ids).Contains(rule);
    }

    /// <summary>Verifies that an inline icon on an element that cannot show one is an unknown member, and a bad one is reported.</summary>
    /// <param name="element">The element's JSON.</param>
    /// <param name="rule">The rule expected.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("""{ "type": "Column", "iconSource": { "file": "a.svg" } }""", "HUI004")]
    [Arguments("""{ "type": "Button", "iconSource": "a.svg" }""", "HUI005")]
    [Arguments("""{ "type": "Button", "iconSource": { } }""", "HUI005")]
    [Arguments("""{ "type": "Button", "iconSource": { "resource": "a.svg" } }""", "HUI021")]
    public async Task InlineIconMistake_IsReported(string element, string rule)
    {
        var outcome = await BindingSamples.Run(BindingSamples.Hub(element, "[]"));

        await Assert.That(outcome.Ids).Contains(rule);
    }

    /// <summary>Verifies that icons before the class are reported out of order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IconsBeforeTheClass_AreReported()
    {
        var outcome = await BindingSamples.Run("""{ "icons": { "a": { "file": "a.svg" } }, "class": "Sample.Bare", "root": { "type": "Column" } }""");

        await Assert.That(outcome.Ids).Contains("HUI028");
    }

    /// <summary>Gets the compiler errors that are not the missing end point generator's body.</summary>
    /// <param name="outcome">The run.</param>
    /// <returns>The errors.</returns>
    private static string[] OtherErrors(GeneratorOutcome outcome) => [.. outcome.Errors.Where(static error => !error.Contains(NoBakedIcons, StringComparison.Ordinal))];

    /// <summary>Makes the hub layout with icons written before its root.</summary>
    /// <param name="icons">The whole icons member, as <c>"icons": { ... }</c>.</param>
    /// <param name="root">The root element's JSON.</param>
    /// <returns>The layout.</returns>
    private static string WithIcons(string icons, string root) =>
        BindingSamples.Hub(root, "[]").Replace(RootMember, $"{icons}, {RootMember}", StringComparison.Ordinal);
}
