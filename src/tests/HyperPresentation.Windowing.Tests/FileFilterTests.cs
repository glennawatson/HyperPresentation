// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks the value behaviour of a file filter: equality over both parts, copying with a change, text and deconstruction.</summary>
public sealed class FileFilterTests
{
    /// <summary>The pattern of the filter the tests make.</summary>
    private const string TextPattern = "*.txt";

    /// <summary>Verifies that a copy is equal and a change to either part makes it different.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Equality_CoversBothParts()
    {
        var filter = new FileFilter("Text", [TextPattern]);

        await Assert.That(filter == (filter with { })).IsTrue();
        await Assert.That(filter.Equals((object)(filter with { }))).IsTrue();
        await Assert.That(filter.GetHashCode()).IsEqualTo((filter with { }).GetHashCode());
        await Assert.That(filter != (filter with { Name = "Other" })).IsTrue();
        await Assert.That(filter.Equals(filter with { Patterns = ["*.md"] })).IsFalse();
        await Assert.That(filter.Equals(new object())).IsFalse();
    }

    /// <summary>Verifies the text and the parts of a filter.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ToStringAndDeconstruct_ShowTheParts()
    {
        var filter = new FileFilter("Text", [TextPattern]);

        var (name, patterns) = filter;

        await Assert.That(filter.ToString()).Contains("Text");
        await Assert.That(name).IsEqualTo("Text");
        await Assert.That(patterns).IsEquivalentTo([TextPattern]);
    }
}
