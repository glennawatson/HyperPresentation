// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Icons;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks the names of inline icons, in the copy of the shared source the layout generator holds.</summary>
public sealed class IconNamesTests
{
    /// <summary>A position in a layout's text.</summary>
    private const int Position = 12;

    /// <summary>Verifies that a name the inline naming made is recognised, and a written name and an empty name are not.</summary>
    /// <param name="name">The name.</param>
    /// <param name="expected">Whether the name is an inline icon's.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("", false)]
    [Arguments("save", false)]
    [Arguments("\u0001Sample.View:3", true)]
    public async Task IsInline_RecognisesOnlyInlineNames(string name, bool expected) =>
        await Assert.That(IconNames.IsInline(name)).IsEqualTo(expected);

    /// <summary>Verifies that an inline name made from a screen and a position is recognised as inline.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Inline_MakesANameThatIsInline() =>
        await Assert.That(IconNames.IsInline(IconNames.Inline("Sample.View", Position))).IsTrue();
}
