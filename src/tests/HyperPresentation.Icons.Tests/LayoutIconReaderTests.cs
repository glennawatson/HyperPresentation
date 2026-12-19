// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks what the bake and the generators read of a layout: its icons, the names its controls use, and where in the file each is.</summary>
public sealed class LayoutIconReaderTests
{
    /// <summary>The path the tests give the layout.</summary>
    private const string Path = "/project/Hub.ui.json";

    /// <summary>A layout with one of every kind of icon use.</summary>
    private const string Full = """
        {
          // The screen's class comes first.
          "class": "Sample.HubView",
          "title": "Hub",
          "icons": {
            "save": { "file": "save.svg", "kind": "SVG", "tint": true, "sizes": [16, 24], "other": [1] },
            "open": { "file": "open.png", "tint": false },
            "bad": { "file": 1, "kind": 2, "tint": "x", "sizes": 3 },
            "plain": 4
          },
          "root": { "type": "Column", "children": [
            { "type": "ToolButton", "iconName": "save" },
            { "type": "Button", "iconSource": { "file": "own.svg", "sizes": [32, "x", 1.5] } },
            { "type": "Button", "iconName": 5 },
            { "type": "Button", "iconSource": 6 }
          ] }
        }
        """;

    /// <summary>Verifies that the reader finds the class, every declaration with what it says, and every name a control uses.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Read_FindsTheDeclarationsAndTheUses()
    {
        var icons = LayoutIconReader.Read(Path, Full)!;

        await Assert.That(icons.Path).IsEqualTo(Path);
        await Assert.That(icons.Screen).IsEqualTo("Sample.HubView");
        await Assert.That(icons.Declared.Length).IsEqualTo(1 + 1 + 1 + 1);
        await Assert.That(icons.Declared[0]).IsEqualTo(icons.Declared[0] with { Name = "save", File = "save.svg", Kind = "svg", Tint = "true", Sizes = "16,24" });
        await Assert.That(icons.Declared[1]).IsEqualTo(icons.Declared[1] with { Name = "open", File = "open.png", Kind = string.Empty, Tint = "false", Sizes = string.Empty });
        await Assert.That(icons.Declared[2]).IsEqualTo(icons.Declared[2] with { Name = "bad", File = string.Empty, Kind = string.Empty, Tint = string.Empty, Sizes = string.Empty });
        await Assert.That(icons.Declared[3].Sizes).IsEqualTo("32,?,?");
        await Assert.That(icons.Used.Length).IsEqualTo(1);
        await Assert.That(icons.Used[0].Name).IsEqualTo("save");
    }

    /// <summary>Verifies that a declaration's tone is read, in lower case, and a tone that is not a string is passed over.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Read_TakesTheToneOfADeclaration()
    {
        const string text = """
            { "class": "Sample.View", "icons": { "a": { "file": "a.svg", "tone": "Green" }, "b": { "file": "b.svg", "tone": 1 }, "c": { "file": "c.svg" } } }
            """;

        var icons = LayoutIconReader.Read(Path, text)!;

        await Assert.That(icons.Declared[0].Tone).IsEqualTo("green");
        await Assert.That(icons.Declared[1].Tone).IsEmpty();
        await Assert.That(icons.Declared[2].Tone).IsEmpty();
    }

    /// <summary>Verifies that where a declaration and a use are is where they are written in the text, in characters.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Read_PlacesAreCharacterOffsetsInTheText()
    {
        var icons = LayoutIconReader.Read(Path, Full)!;
        var declared = icons.Declared[0];
        var inline = icons.Declared[3];

        await Assert.That(Full.Substring(declared.Start, declared.Length)).IsEqualTo("""{ "file": "save.svg", "kind": "SVG", "tint": true, "sizes": [16, 24], "other": [1] }""");
        await Assert.That(Full.Substring(icons.Used[0].Start, icons.Used[0].Length)).IsEqualTo("\"save\"");
        await Assert.That(inline.Name).IsEqualTo(IconNames.Inline("Sample.HubView", Full.IndexOf("{ \"file\": \"own.svg\"", StringComparison.Ordinal)));
        await Assert.That(IconNames.IsInline(inline.Name)).IsTrue();
        await Assert.That(IconNames.IsInline(declared.Name)).IsFalse();
        await Assert.That(IconNames.IsInline(string.Empty)).IsFalse();
    }

    /// <summary>Verifies that characters before a name, as in text with wide characters or a byte order mark, are counted as characters and not bytes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Read_WideCharacters_CountAsCharacters()
    {
        const string text = "﻿{ \"class\": \"Sample.View\", \"title\": \"中é\", \"root\": { \"type\": \"ToolButton\", \"iconName\": \"mark\" } }";

        var icons = LayoutIconReader.Read(Path, text)!;

        await Assert.That(text.Substring(icons.Used[0].Start, icons.Used[0].Length)).IsEqualTo("\"mark\"");
    }

    /// <summary>Verifies that text that is not a layout that names a class is read as nothing.</summary>
    /// <param name="text">The text.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("")]
    [Arguments("not json")]
    [Arguments("[1, 2]")]
    [Arguments("{ \"root\": { } }")]
    [Arguments("{ \"class\": 1 }")]
    [Arguments("{ \"class\": \"A\", \"root\": ")]
    public async Task Read_WhatIsNotALayout_GivesNull(string text) => await Assert.That(LayoutIconReader.Read(Path, text)).IsNull();

    /// <summary>Fuzzes the reader: any text is read or refused and never throws.</summary>
    [Test]
    [Category("Fuzz")]
    public void Read_AnyText_NeverThrows() => Gen.String.Sample(static text => _ = LayoutIconReader.Read(Path, text), iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes the reader with a layout cut short or changed anywhere: it never throws, and what it finds is inside the text.</summary>
    [Test]
    [Category("Fuzz")]
    public void Read_DamagedLayouts_FindOnlyPlacesInTheText() =>
        Gen.Select(Gen.Int[0, Full.Length], Gen.Int[0, Full.Length - 1], Gen.Char).Sample(
            static (cut, at, value) =>
            {
                var text = at < cut ? string.Concat(Full.AsSpan(0, at), value.ToString(), Full.AsSpan(at + 1, cut - at - 1)) : Full[..cut];
                var icons = LayoutIconReader.Read(Path, text);
                if (icons is not null && (icons.Declared.Any(item => !Inside(text, item.Start, item.Length)) || icons.Used.Any(item => !Inside(text, item.Start, item.Length))))
                {
                    throw new InvalidOperationException("A place is outside the text.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Tells whether a stretch is inside a text.</summary>
    /// <param name="text">The text.</param>
    /// <param name="start">Where the stretch starts.</param>
    /// <param name="length">How long it is.</param>
    /// <returns><see langword="true"/> when the stretch is inside the text.</returns>
    private static bool Inside(string text, int start, int length) => start >= 0 && start + length <= text.Length;
}
