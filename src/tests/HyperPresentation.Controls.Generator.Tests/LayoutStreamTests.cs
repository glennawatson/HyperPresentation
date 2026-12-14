// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text.Json;
using CsCheck;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks how a layout streams through the JSON reader: tokens, text, places in the file and the buffer it rents.</summary>
public sealed class LayoutStreamTests
{
    /// <summary>A pair of surrogates that UTF-8 writes in four bytes.</summary>
    private const string Smile = "😀";

    /// <summary>The string after the one under test, whose place is checked.</summary>
    private const string Next = "\"x\"";

    /// <summary>The most parts a generated string has.</summary>
    private const int MaxParts = 3_000;

    /// <summary>The length of a string longer than the buffer the stream starts with.</summary>
    private const int LongLength = 10_000;

    /// <summary>The first place tried for a surrogate pair, well before the end of the first chunk.</summary>
    private const int FirstPlace = 1_300;

    /// <summary>The last place tried for a surrogate pair, well after the end of the first chunk.</summary>
    private const int LastPlace = 1_400;

    /// <summary>The parts generated strings are made of: characters of one to four bytes, and characters JSON escapes.</summary>
    private static readonly string[] Parts = ["a", "é", "€", Smile, "\"", "\\", "\n"];

    /// <summary>Each part as JSON writes it inside a string.</summary>
    private static readonly string[] Written = ["a", "é", "€", Smile, "\\\"", "\\\\", "\\n"];

    /// <summary>Verifies that escaped names and strings are read unescaped and matched by name.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EscapedText_IsUnescaped()
    {
        using var json = new LayoutStream("""{ "x\"y": "a\"b" }""");
        _ = json.Read();
        _ = json.NextMember();
        var matched = json.Is("x\"y");
        var other = json.Is("view");
        var name = json.Text();
        _ = json.Read();
        var value = json.Text();

        await Assert.That(matched).IsTrue();
        await Assert.That(other).IsFalse();
        await Assert.That(name).IsEqualTo("x\"y");
        await Assert.That(value).IsEqualTo("a\"b");
    }

    /// <summary>Verifies that a name matches only one of the keys, and no key matches another name.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Key_FindsOnlyItsName()
    {
        using var json = new LayoutStream("""{ "view": 1, "binder": 2 }""");
        _ = json.Read();
        _ = json.NextMember();
        var view = json.Key(["bind", "view"]);
        _ = json.Read();
        _ = json.NextMember();
        var none = json.Key(["bind", "view"]);

        await Assert.That(view).IsEqualTo("view");
        await Assert.That(none).IsNull();
    }

    /// <summary>Verifies that places are counted in the file's characters, past characters of two, three and four bytes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Span_CountsCharacters()
    {
        const string Text = $$"""["é€{{Smile}}", "x"]""";
        using var json = new LayoutStream(Text);
        _ = json.Read();
        _ = json.NextItem();
        var first = json.Span;
        _ = json.NextItem();
        var second = json.Span;

        await Assert.That(first.Start).IsEqualTo(Text.IndexOf('"', StringComparison.Ordinal));
        await Assert.That(first.End).IsEqualTo(Text.IndexOf(',', StringComparison.Ordinal));
        await Assert.That(second.Start).IsEqualTo(Text.IndexOf(Next, StringComparison.Ordinal));
        await Assert.That(second.Length).IsEqualTo(Next.Length);
    }

    /// <summary>
    /// Verifies that any string of characters of one to four bytes, quotes, backslashes and line breaks reads back whole, and the
    /// token after it is placed at its character in the file.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public Task AnyString_ReadsBackInPlace() =>
        Gen.Int[0, Parts.Length - 1].Array[0, MaxParts].SampleAsync(static async picks =>
        {
            var text = string.Concat(picks.Select(static pick => Parts[pick]));
            var written = string.Concat(picks.Select(static pick => Written[pick]));
            var file = $$"""["{{written}}", "x"]""";
            using var json = new LayoutStream(file);
            _ = json.Read();
            _ = json.NextItem();
            var read = json.Text();
            _ = json.NextItem();

            await Assert.That(read).IsEqualTo(text);
            await Assert.That(json.Span.Start).IsEqualTo(file.LastIndexOf(Next, StringComparison.Ordinal));
        });

    /// <summary>Verifies that a byte order mark is passed over and still counted as a character of the file.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ByteOrderMark_IsPassedOver()
    {
        using var json = new LayoutStream("\xFEFF{ }");
        var read = json.Read();

        await Assert.That(read).IsTrue();
        await Assert.That(json.Token).IsEqualTo(JsonTokenType.StartObject);
        await Assert.That(json.Span.Start).IsEqualTo(1);
    }

    /// <summary>Verifies that text with no JSON value is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EmptyText_IsRefused()
    {
        using var json = new LayoutStream(string.Empty);

        await Assert.That(json.Read).Throws<JsonException>();
    }

    /// <summary>Verifies that a string longer than the buffer grows the buffer and is read whole, with the token after it in place.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LongString_GrowsTheBuffer()
    {
        var text = new string('a', LongLength);
        var file = $$"""["{{text}}", "x"]""";
        using var json = new LayoutStream(file);
        _ = json.Read();
        _ = json.NextItem();
        var read = json.Text();
        _ = json.NextItem();

        await Assert.That(read).IsEqualTo(text);
        await Assert.That(json.Span.Start).IsEqualTo(file.LastIndexOf(Next, StringComparison.Ordinal));
    }

    /// <summary>
    /// Verifies that a surrogate pair at any place in a long string, including where one chunk of the text ends and the next begins,
    /// is encoded whole and counted as two characters.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SurrogatePair_IsNeverSplit()
    {
        // The first chunk of a 4096 byte buffer ends near character 1365, so every place around it is tried.
        for (var before = FirstPlace; before <= LastPlace; before++)
        {
            var text = new string('a', before) + Smile + new string('b', LongLength);
            var file = $$"""["{{text}}", "x"]""";
            using var json = new LayoutStream(file);
            _ = json.Read();
            _ = json.NextItem();
            var read = json.Text();
            _ = json.NextItem();

            await Assert.That(read).IsEqualTo(text);
            await Assert.That(json.Span.Start).IsEqualTo(file.LastIndexOf(Next, StringComparison.Ordinal));
        }
    }

    /// <summary>Verifies that the place of an error is found by its line and byte, in the file's characters.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Place_FindsTheError()
    {
        const string Literal = "tru";
        const string Text = $$"""
            {
              "é€{{Smile}}": {{Literal}} }
            """;
        using var json = new LayoutStream(Text);
        var failure = await Assert.That(() => ReadToEnd(json)).Throws<JsonException>();

        var start = json.Place(failure!).Start;
        var at = Text.IndexOf(Literal, StringComparison.Ordinal);

        await Assert.That(start).IsGreaterThanOrEqualTo(at);
        await Assert.That(start).IsLessThanOrEqualTo(at + Literal.Length + 1);
    }

    /// <summary>Verifies that passing over the rest of an array leaves the stream on the array's end.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SkipItems_EndsOnTheArrayEnd()
    {
        using var json = new LayoutStream("""[1, [2], { "a": 3 }, 4]""");
        _ = json.Read();
        _ = json.NextItem();
        json.SkipItems();

        await Assert.That(json.Token).IsEqualTo(JsonTokenType.EndArray);
        await Assert.That(json.Read()).IsFalse();
    }

    /// <summary>Verifies that the buffer is returned once, however often the stream is disposed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_Twice_IsSafe()
    {
        var json = new LayoutStream("{}");
        json.Dispose();
        json.Dispose();

        await Assert.That(json.Token).IsEqualTo(JsonTokenType.None);
    }

    /// <summary>Reads every token to the end of the text.</summary>
    /// <param name="json">The stream.</param>
    private static void ReadToEnd(LayoutStream json)
    {
        var more = true;
        while (more)
        {
            more = json.Read();
        }
    }
}
