// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks a layout can set a text field's input rules and bind its edit handler to a view model, with no member of the field named in the generator.</summary>
public sealed class TextInputRulesLayoutTests
{
    /// <summary>A view model that gives a text field its edit handler and its words for a refusal.</summary>
    private const string RulesModel = """
        namespace Sample;

        using HyperPresentation.Controls.Elements;

        public sealed class Rules
        {
            public TextEditHandler Handler { get; } = static (in TextEdit edit) => TextEditVerdict.Accept;
            public System.IObservable<string> Words { get; } = null!;
            public string Hint { get; set; } = "";
        }
        """;

    /// <summary>Verifies the rules turn into the properties of the field, and the handler binds to a view model member.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Rules_AreSetFromTheLayout()
    {
        const string root = """
            {
              "type": "Column",
              "children": [
                { "type": "TextField", "maxLength": 8, "casing": "upper", "characterSet": "hexadecimal", "allowedCharacters": "a-f0-9\\-", "refusalMessage": "Only hex digits" },
                { "type": "TextField", "mask": "(000) 000-0000", "characterSet": "digits", "editHandler": { "bind": "Handler", "mode": "oneTime" } },
                { "type": "TextField", "kind": "multiLine", "maxLength": 200, "casing": "lower", "refusalMessage": { "bind": "Hint", "mode": "oneTime" } }
              ]
            }
            """;

        const string layout = $$"""{ "class": "Sample.View", "viewModel": "Sample.Rules", "root": {{root}} }""";
        var outcome = await GeneratorRun.Run(layout, RulesModel);

        await Assert.That(outcome.Ids).IsEmpty();
        await Assert.That(outcome.Errors).IsEmpty();
        await Assert.That(outcome.Generated).Contains("MaxLength = 8");
        await Assert.That(outcome.Generated).Contains("Casing = global::HyperPresentation.Controls.Elements.TextCasing.Upper");
        await Assert.That(outcome.Generated).Contains("CharacterSet = global::HyperPresentation.Controls.Elements.TextCharacterSet.Hexadecimal");
        await Assert.That(outcome.Generated).Contains("AllowedCharacters = ");
        await Assert.That(outcome.Generated).Contains("viewModel.Handler");
    }

    /// <summary>Verifies a value that is not one of the set's names is reported where it is.</summary>
    /// <param name="member">The member written.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("\"characterSet\": \"emoji\"")]
    [Arguments("\"casing\": \"title\"")]
    [Arguments("\"maxLength\": \"many\"")]
    public async Task WrongValue_IsReported(string member)
    {
        var outcome = await GeneratorRun.Run(GeneratorRun.Layout($$"""{ "type": "TextField", {{member}} }"""), GeneratorRun.Model);

        await Assert.That(outcome.Ids).IsNotEmpty();
    }
}
