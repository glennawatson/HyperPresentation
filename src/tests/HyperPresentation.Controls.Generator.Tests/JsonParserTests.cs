// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Generator.Json;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks the layout's JSON reader: every kind of value, comments, escapes, skipping, and the errors for broken text.</summary>
public sealed class JsonParserTests
{
    /// <summary>Where the object starts in the walking test's text, after two spaces.</summary>
    private const int LayoutStart = 2;

    /// <summary>The length of a one letter name with its quotes.</summary>
    private const int NameWithQuotes = 3;

    /// <summary>Verifies that every kind of value is read with its text and place.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReadValue_ReadsEveryKind()
    {
        var parser = JsonParser.Open("""
            { "a": [ 1, -2.5, 3e+2, 4E-1, 5e7 ], "b": true, "c": false, "d": null, "e": "x" , "f": {} , "g": [] }
            """);

        var node = parser.ReadValue();

        await Assert.That(node.Kind).IsEqualTo(JsonKind.Object);
        await Assert.That(node.Member("a")!.Value.Items.Select(static item => item.Text)).IsEquivalentTo(["1", "-2.5", "3e+2", "4E-1", "5e7"]);
        await Assert.That(node.Member("b")!.Value.Kind).IsEqualTo(JsonKind.True);
        await Assert.That(node.Member("c")!.Value.Kind).IsEqualTo(JsonKind.False);
        await Assert.That(node.Member("d")!.Value.Kind).IsEqualTo(JsonKind.Null);
        await Assert.That(node.Member("e")!.Value.Text).IsEqualTo("x");
        await Assert.That(node.Member("f")!.Value.Members).IsEmpty();
        await Assert.That(node.Member("g")!.Value.Items).IsEmpty();
        await Assert.That(node.Member("missing")).IsNull();
    }

    /// <summary>Verifies that every escape in a string is read.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReadValue_ReadsEscapes()
    {
        var parser = JsonParser.Open("\"q\\\" b\\\\ s\\/ \\b\\f\\n\\r\\t \\u0041\"");

        var node = parser.ReadValue();

        await Assert.That(node.Text).IsEqualTo("q\" b\\ s/ \b\f\n\r\t A");
    }

    /// <summary>Verifies that line and block comments are skipped, and a slash that starts neither is left to be an error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Comments_AreSkipped()
    {
        var parser = JsonParser.Open("// one\n /* two */ [ 1 // end of file");

        parser.StartArray();
        var open = parser.NextItem(true);
        var value = parser.ReadValue();

        await Assert.That(open).IsTrue();
        await Assert.That(value.Text).IsEqualTo("1");
        await Assert.That(parser.PeekValue()).IsEqualTo('\0');
    }

    /// <summary>Verifies that the reader moves member by member, and a place can be saved and returned to.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NextMember_WalksTheMembersAndPositionRestores()
    {
        var parser = JsonParser.Open("""  { "a": 1, "b": [1, 2] }  """);

        var start = parser.StartObject();
        var first = parser.NextMember(true, out var firstName, out var firstSpan);
        var saved = parser.Position;
        parser.SkipValue();
        var second = parser.NextMember(false, out var secondName, out _);
        parser.SkipValue();
        var done = parser.NextMember(false, out var endName, out _);
        parser.End();
        parser.Position = saved;

        await Assert.That(start).IsEqualTo(LayoutStart);
        await Assert.That(first).IsTrue();
        await Assert.That(firstName).IsEqualTo("a");
        await Assert.That(firstSpan.Length).IsEqualTo(NameWithQuotes);
        await Assert.That(second).IsTrue();
        await Assert.That(secondName).IsEqualTo("b");
        await Assert.That(done).IsFalse();
        await Assert.That(endName).IsEmpty();
        await Assert.That(parser.ReadValue().Text).IsEqualTo("1");
    }

    /// <summary>Verifies that skipping passes over nested objects, arrays and strings holding brackets, and a plain value.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SkipValue_PassesOverNestedValues()
    {
        var parser = JsonParser.Open("""[ { "a": "]}" , "b": [ [ ] ] } , 7 ]""");

        parser.StartArray();
        _ = parser.NextItem(true);
        parser.SkipValue();
        _ = parser.NextItem(false);
        parser.SkipValue();
        var more = parser.NextItem(false);

        await Assert.That(more).IsFalse();
    }

    /// <summary>Verifies that skipping a plain value reads it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SkipValue_PlainValueIsRead()
    {
        var parser = JsonParser.Open("12 ");

        parser.SkipValue();

        await Assert.That(parser.PeekValue()).IsEqualTo('\0');
    }

    /// <summary>Verifies that text that is not JSON is refused, with a format error.</summary>
    /// <param name="text">The broken text.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("")]
    [Arguments("?")]
    [Arguments("\"open")]
    [Arguments("\"open\n\"")]
    [Arguments("\"\\q\"")]
    [Arguments("\"\\!\"")]
    [Arguments("\"\\0\"")]
    [Arguments("\"\\]\"")]
    [Arguments("\"\\c\"")]
    [Arguments("\"\\g\"")]
    [Arguments("\"\\o\"")]
    [Arguments("\"\\s\"")]
    [Arguments("\"\\z\"")]
    [Arguments("!")]
    [Arguments("#")]
    [Arguments(".")]
    [Arguments(":")]
    [Arguments("]")]
    [Arguments("g")]
    [Arguments("o")]
    [Arguments("u")]
    [Arguments("|")]
    [Arguments("~")]
    [Arguments("\"\\u12\"")]
    [Arguments("\"\\u12G4\"")]
    [Arguments("-")]
    [Arguments("1.")]
    [Arguments("1e")]
    [Arguments("tru")]
    [Arguments("nul")]
    [Arguments("[1 2]")]
    [Arguments("[1")]
    [Arguments("{ \"a\" 1 }")]
    [Arguments("{ \"a\": 1 ")]
    [Arguments("/* open")]
    public async Task ReadValue_BrokenTextIsRefused(string text) =>
        await Assert.That(() => JsonParser.Open(text).ReadValue()).Throws<FormatException>();

    /// <summary>Verifies that a skipped value that never ends, and text after the layout, are refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SkipValueAndEnd_RefuseBrokenText()
    {
        await Assert.That(static () => JsonParser.Open("[ [ 1 ]").SkipValue()).Throws<FormatException>();
        await Assert.That(static () => JsonParser.Open("{} x").End()).Throws<FormatException>();
        await Assert.That(static () => JsonParser.Open("a").StartObject()).Throws<FormatException>();
    }

    /// <summary>Verifies that a lone slash is not a comment and so is an unexpected character.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ALoneSlash_IsNotAComment()
    {
        await Assert.That(static () => JsonParser.Open("/ 1").ReadValue()).Throws<FormatException>();
        await Assert.That(static () => JsonParser.Open("1 /").End()).Throws<FormatException>();
    }
}
