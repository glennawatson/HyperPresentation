// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Painting;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks a series' values are read as a span, in place when they are an array or a list and copied when they are not.</summary>
public sealed class ChartValuesTests
{
    /// <summary>A value of one.</summary>
    private const double One = 1;

    /// <summary>A value of two.</summary>
    private const double Two = 2;

    /// <summary>A value of three.</summary>
    private const double Three = 3;

    /// <summary>Checks an array is read where it is.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Span_OfAnArray_IsTheArray()
    {
        double[] values = [One, Two, Three];

        await Assert.That(Copy(values)).IsEquivalentTo(values);
        await Assert.That(ReadsInPlace(values)).IsTrue();
    }

    /// <summary>Checks a list is read where it is.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Span_OfAList_IsTheList()
    {
        double[] expected = [One, Two, Three];
        List<double> values = [.. expected];

        await Assert.That(Copy(values)).IsEquivalentTo(expected);
        await Assert.That(ReadsInPlace(values)).IsTrue();
    }

    /// <summary>Checks any other list is copied, and what is copied is the values in order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Span_OfAnotherList_IsACopy()
    {
        double[] expected = [One, Two, Three];
        var values = new ReadOnlyCollection<double>(expected);

        await Assert.That(Copy(values)).IsEquivalentTo(expected);
        await Assert.That(ReadsInPlace(values)).IsFalse();
    }

    /// <summary>Checks no values give an empty span whichever kind of list holds them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Span_OfNoValues_IsEmpty()
    {
        double[] none = [];
        List<double> noneListed = [];

        await Assert.That(Copy(none)).IsEmpty();
        await Assert.That(Copy(noneListed)).IsEmpty();
        await Assert.That(Copy(new ReadOnlyCollection<double>(none))).IsEmpty();
    }

    /// <summary>Reads values through a lease and copies them out.</summary>
    /// <param name="values">The values.</param>
    /// <returns>A copy of what the lease read.</returns>
    private static double[] Copy(IReadOnlyList<double> values)
    {
        using var lease = new ChartValues(values);
        return [.. lease.Span];
    }

    /// <summary>Gets whether a lease reads the values where they are stored, with no copy.</summary>
    /// <param name="values">The values, at least one.</param>
    /// <returns><see langword="true"/> when the lease's first value is the first value stored.</returns>
    private static bool ReadsInPlace(IReadOnlyList<double> values)
    {
        using var lease = new ChartValues(values);
        var stored = values switch
        {
            double[] array => array.AsSpan(),
            List<double> list => System.Runtime.InteropServices.CollectionsMarshal.AsSpan(list),
            _ => default,
        };
        return !stored.IsEmpty && Unsafe.AreSame(in lease.Span[0], in stored[0]);
    }
}
