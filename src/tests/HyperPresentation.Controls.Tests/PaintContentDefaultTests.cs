// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;

namespace HyperPresentation.Controls.Tests;

/// <summary>
/// Checks that the content records painters take give empty text and lists, never null, when made with <see langword="default"/>,
/// which never runs their initializers.
/// </summary>
public sealed class PaintContentDefaultTests
{
    /// <summary>Verifies that a default menu row has no text and no shortcut.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MenuRow_Default_HasEmptyText()
    {
        var row = default(MenuRow);

        using (Assert.Multiple())
        {
            await Assert.That(row.Text).IsEmpty();
            await Assert.That(row.Shortcut).IsEmpty();
        }
    }

    /// <summary>Verifies that a default text field's content has no text and no placeholder.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TextFieldContent_Default_HasEmptyText()
    {
        var content = default(TextFieldContent);

        using (Assert.Multiple())
        {
            await Assert.That(content.Text).IsEmpty();
            await Assert.That(content.Placeholder).IsEmpty();
        }
    }

    /// <summary>Verifies that a default list's content has no items.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ListContent_Default_HasNoItems() => await Assert.That(default(ListContent).Items).IsEmpty();
}
