// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Generator.Pooling;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks the rented array builder the generator collects items with.</summary>
public sealed class ArrayBuilderTests
{
    /// <summary>More items than the builder rents for up front, so it grows more than once.</summary>
    private const int Many = 40;

    /// <summary>Verifies that items keep their order as the builder grows, and the copy holds exactly them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Add_GrowsAndKeepsOrder()
    {
        using var items = new ArrayBuilder<string>();
        for (var i = 0; i < Many; i++)
        {
            items.Add(i.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        var copy = items.ToArray();

        await Assert.That(items.Count).IsEqualTo(Many);
        await Assert.That(copy.Length).IsEqualTo(Many);
        await Assert.That(copy[Many - 1]).IsEqualTo("39");
        await Assert.That(items[0]).IsEqualTo("0");
        await Assert.That(items.WrittenSpan.Length).IsEqualTo(Many);
    }

    /// <summary>Verifies that an empty builder gives the shared empty array, and disposing twice is harmless.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ToArray_OfNothingIsEmptyAndDisposeIsRepeatable()
    {
        var items = new ArrayBuilder<int>();

        await Assert.That(items.ToArray()).IsSameReferenceAs(Array.Empty<int>());

        items.Add(1);
        items.Dispose();
        items.Dispose();

        await Assert.That(items.Count).IsEqualTo(0);
    }
}
