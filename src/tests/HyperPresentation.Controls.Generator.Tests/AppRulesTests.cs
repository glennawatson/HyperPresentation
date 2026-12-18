// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Rules = HyperPresentation.App.Description.AppRules;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks the rules an app's description must meet: names, versions and link schemes.</summary>
public sealed class AppRulesTests
{
    /// <summary>The most characters an app's id may have.</summary>
    private const int LongestId = 255;

    /// <summary>The first part of the ids built to reach the limit, with its dot.</summary>
    private const string Prefix = "org.";

    /// <summary>Verifies which texts are a reverse domain name every system takes.</summary>
    /// <param name="text">The text.</param>
    /// <param name="valid">Whether it is one.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("org.example.app", true)]
    [Arguments("org.my-example.my_app2", true)]
    [Arguments("example", false)]
    [Arguments("org..app", false)]
    [Arguments("org.1app", false)]
    [Arguments("org.my app", false)]
    public async Task IsId_IsADottedReverseDomain(string text, bool valid) =>
        await Assert.That(Rules.IsId(text)).IsEqualTo(valid);

    /// <summary>Verifies an id over the longest length is refused, and one at it is not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsId_IsRefusedOnlyOverTheLongestLength()
    {
        var atTheLimit = $"org.{new string('a', LongestId - Prefix.Length)}";
        var overTheLimit = $"{atTheLimit}a";

        using (Assert.Multiple())
        {
            await Assert.That(Rules.IsId(atTheLimit)).IsTrue();
            await Assert.That(Rules.IsId(overTheLimit)).IsFalse();
        }
    }

    /// <summary>Verifies which texts can be a macOS bundle identifier.</summary>
    /// <param name="text">The text.</param>
    /// <param name="valid">Whether it can.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("org.example-1.app", true)]
    [Arguments("", false)]
    [Arguments("org.my app", false)]
    [Arguments("org.my_app", false)]
    public async Task IsBundleIdentifier_IsLettersDigitsDashesAndDots(string text, bool valid) =>
        await Assert.That(Rules.IsBundleIdentifier(text)).IsEqualTo(valid);

    /// <summary>Verifies the version a person sees drops the build's metadata and nothing else.</summary>
    /// <param name="text">The build's version.</param>
    /// <param name="expected">The version a person is shown.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("1.2.0", "1.2.0")]
    [Arguments("1.2.0-alpha.3", "1.2.0-alpha.3")]
    [Arguments("1.2.0-alpha.3+abc", "1.2.0-alpha.3")]
    [Arguments("1.2.0+abc+def", "1.2.0")]
    [Arguments("+abc", "")]
    public async Task ReleaseVersion_DropsTheMetadata(string text, string expected) =>
        await Assert.That(Rules.ReleaseVersion(text)).IsEqualTo(expected);

    /// <summary>Verifies the numeric version drops the label and the metadata.</summary>
    /// <param name="text">The build's version.</param>
    /// <param name="expected">The numbers alone.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("1.2.0", "1.2.0")]
    [Arguments("1.2.0+abc", "1.2.0")]
    [Arguments("1.2.0-alpha.3", "1.2.0")]
    [Arguments("1.2.0-alpha.3+abc", "1.2.0")]
    [Arguments("-alpha", "")]
    public async Task NumericVersion_KeepsTheNumbersOnly(string text, string expected) =>
        await Assert.That(Rules.NumericVersion(text)).IsEqualTo(expected);

    /// <summary>Verifies which texts are a link scheme.</summary>
    /// <param name="text">The text.</param>
    /// <param name="valid">Whether it is one.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("hyperpdf", true)]
    [Arguments("web+app", true)]
    [Arguments("a-b.c9", true)]
    [Arguments("", false)]
    [Arguments("1app", false)]
    [Arguments("App", false)]
    [Arguments("my_app", false)]
    [Arguments("my app", false)]
    [Arguments("a{b", false)]
    [Arguments("{ab", false)]
    [Arguments("a:b", false)]
    [Arguments("a/b", false)]
    [Arguments("a@b", false)]
    [Arguments("é", false)]
    public async Task IsScheme_IsLowerCaseLettersDigitsAndTheAllowedMarks(string text, bool valid) =>
        await Assert.That(Rules.IsScheme(text)).IsEqualTo(valid);
}
