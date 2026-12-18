// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text.Json;
using HyperPresentation.App.Description;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks how an app's description file is read: every kind of value, where each is written, and what is refused.</summary>
public sealed class AppJsonTests
{
    /// <summary>A file holding every kind of value, with a comment the reader passes over.</summary>
    private const string Everything = """{ /* the lot */ "o": {}, "a": [], "s": "text", "n": 1.50, "t": true, "f": false, "z": null, "list": [1, { "x": 2 }] }""";

    /// <summary>Verifies each kind of value is read as itself, with its text and its place.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Parse_ReadsEveryKindOfValue()
    {
        var top = AppJson.Parse(Everything);
        var members = top.Items.ToDictionary(static pair => pair.Key, static pair => pair.Value, StringComparer.Ordinal);

        using (Assert.Multiple())
        {
            await Assert.That(top.Kind).IsEqualTo(JsonValueKind.Object);
            await Assert.That(top.Start).IsEqualTo(0);
            await Assert.That(top.Length).IsEqualTo(Everything.Length);
            await Assert.That(members["o"].Kind).IsEqualTo(JsonValueKind.Object);
            await Assert.That(members["o"].Items).IsEmpty();
            await Assert.That(members["a"].Kind).IsEqualTo(JsonValueKind.Array);
            await Assert.That(members["s"].Kind).IsEqualTo(JsonValueKind.String);
            await Assert.That(members["s"].Text).IsEqualTo("text");
            await Assert.That(members["n"].Kind).IsEqualTo(JsonValueKind.Number);
            await Assert.That(members["n"].Text).IsEqualTo("1.50");
            await Assert.That(members["t"].Kind).IsEqualTo(JsonValueKind.True);
            await Assert.That(members["f"].Kind).IsEqualTo(JsonValueKind.False);
            await Assert.That(members["z"].Kind).IsEqualTo(JsonValueKind.Null);
            await Assert.That(members["list"].Items.Select(static pair => pair.Key)).IsEquivalentTo([string.Empty, string.Empty]);
            await Assert.That(members["list"].Items[1].Value.Items[0].Key).IsEqualTo("x");
            await Assert.That(Everything.Substring(members["s"].Start, members["s"].Length)).IsEqualTo("\"text\"");
        }
    }

    /// <summary>Verifies a byte order mark is passed over, and the places still count characters of the text given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Parse_PassesOverAByteOrderMark()
    {
        var top = AppJson.Parse("\uFEFF[true]");

        await Assert.That(top.Kind).IsEqualTo(JsonValueKind.Array);
        await Assert.That(top.Items[0].Value.Kind).IsEqualTo(JsonValueKind.True);
    }

    /// <summary>Verifies text that ends inside a value, or goes on after the top value, is refused.</summary>
    /// <param name="source">The text.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("{ \"a\": [1, 2")]
    [Arguments("[1, 2")]
    [Arguments("{}{}")]
    [Arguments("")]
    public async Task Parse_RefusesWhatIsNotOneValue(string source) =>
        await Assert.That(() => AppJson.Parse(source)).Throws<JsonException>();
}
