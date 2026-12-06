// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks the helpers that change the case of names, test for identifiers and write literals.</summary>
public sealed class NamesTests
{
    /// <summary>Verifies that the first letter is made upper case, and an empty or already upper case name is left.</summary>
    /// <param name="name">The name.</param>
    /// <param name="expected">The result.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("", "")]
    [Arguments("text", "Text")]
    [Arguments("Text", "Text")]
    [Arguments("t", "T")]
    public async Task Pascal_RaisesTheFirstLetter(string name, string expected) =>
        await Assert.That(Names.Pascal(name)).IsEqualTo(expected);

    /// <summary>Verifies that the first letter is made lower case, and an empty or already lower case name is left.</summary>
    /// <param name="name">The name.</param>
    /// <param name="expected">The result.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("", "")]
    [Arguments("Text", "text")]
    [Arguments("text", "text")]
    public async Task Camel_LowersTheFirstLetter(string name, string expected) =>
        await Assert.That(Names.Camel(name)).IsEqualTo(expected);

    /// <summary>Verifies that only a name that is a valid identifier and not a keyword is an identifier.</summary>
    /// <param name="name">The name.</param>
    /// <param name="expected">Whether it is an identifier.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("title", true)]
    [Arguments("class", false)]
    [Arguments("two words", false)]
    [Arguments("", false)]
    public async Task IsIdentifier_RefusesKeywordsAndBadNames(string name, bool expected) =>
        await Assert.That(Names.IsIdentifier(name)).IsEqualTo(expected);

    /// <summary>Verifies that the names the generated class already uses are reserved.</summary>
    /// <param name="name">The name.</param>
    /// <param name="expected">Whether it is reserved.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("Content", true)]
    [Arguments("Build", true)]
    [Arguments("Bind", true)]
    [Arguments("OnBuilt", true)]
    [Arguments("OnBound", true)]
    [Arguments("Title", false)]
    public async Task IsReserved_NamesWhatTheClassUses(string name, bool expected) =>
        await Assert.That(Names.IsReserved(name)).IsEqualTo(expected);
}
