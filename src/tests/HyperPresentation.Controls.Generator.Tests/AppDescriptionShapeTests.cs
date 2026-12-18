// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text.Json;
using HyperPresentation.App.Description;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks the reading of each kind of value in <c>app.ui.json</c>, and of wrong words.</summary>
public sealed class AppDescriptionShapeTests
{
    /// <summary>Verifies every kind of JSON value is read as itself, with its text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Parse_TakesEachKindOfValue()
    {
        var read = AppJson.Parse("""[{}, [], "word", 12.5, true, false, null]""");

        var kinds = read.Items.ConvertAll(static item => item.Value.Kind);
        await Assert.That(read.Kind).IsEqualTo(JsonValueKind.Array);
        await Assert.That(kinds).IsEquivalentTo(
            [JsonValueKind.Object, JsonValueKind.Array, JsonValueKind.String, JsonValueKind.Number, JsonValueKind.True, JsonValueKind.False, JsonValueKind.Null]);
        await Assert.That(read.Items.ConvertAll(static item => item.Value.Text)).IsEquivalentTo([string.Empty, string.Empty, "word", "12.5", string.Empty, string.Empty, string.Empty]);
    }

    /// <summary>Verifies a word of a desktop's lists that is empty, has a separator or spans lines is refused.</summary>
    /// <param name="member">The list.</param>
    /// <param name="word">The word, as JSON writes it.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("categories", "")]
    [Arguments("categories", "Office;Viewer")]
    [Arguments("categories", "Off\\nice")]
    [Arguments("keywords", "")]
    [Arguments("keywords", "a;b")]
    [Arguments("keywords", "a\\nb")]
    public async Task LinuxWords_AreJudged(string member, string word)
    {
        var problems = new List<AppProblem>();

        _ = AppDescriptionReader.Read($$"""{ "name": "A", "id": "a.b", "linux": { "{{member}}": ["{{word}}"] } }""", problems);

        await Assert.That(problems.Exists(static problem => problem.Kind == AppProblemKind.BadValue)).IsTrue();
    }

    /// <summary>Verifies each kind a member must be is named when it is something else.</summary>
    /// <param name="member">The member, with a value of the wrong kind.</param>
    /// <param name="expected">The words expected.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("\"window\": 1", "an object")]
    [Arguments("\"links\": 1", "a list")]
    [Arguments("\"window\": { \"width\": \"wide\" }", "a number")]
    [Arguments("\"publisher\": 1", "text")]
    public async Task WrongKinds_AreNamed(string member, string expected)
    {
        var problems = new List<AppProblem>();

        _ = AppDescriptionReader.Read($$"""{ "name": "A", "id": "a.b", {{member}} }""", problems);

        await Assert.That(problems.Exists(problem => problem.Message.EndsWith($"must be {expected}", StringComparison.Ordinal))).IsTrue();
    }

    /// <summary>Verifies a member of an object that is not there is reported as missing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Require_OfNoObject_Reports()
    {
        var problems = new List<AppProblem>();

        new AppObject(null, "absent.", problems).Require("name", string.Empty);

        await Assert.That(problems[0].Kind).IsEqualTo(AppProblemKind.Missing);
    }

    /// <summary>Verifies macOS settings read twice give the same both times.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MacSettings_ReadTwice_AreTheSame()
    {
        const string Text = """
            { "name": "A", "id": "a.b", "macos": { "bundleIdentifier": "a.b", "category": "public.app-category.productivity", "minimumSystemVersion": "26.0" } }
            """;

        var first = AppDescriptionReader.Read(Text, []).MacOS;
        var second = AppDescriptionReader.Read(Text, []).MacOS;

        await Assert.That(second.Category).IsEqualTo(first.Category);
        await Assert.That(second.BundleIdentifier).IsEqualTo(first.BundleIdentifier);
        await Assert.That(second.MinimumSystemVersion).IsEqualTo("26.0");
    }
}
