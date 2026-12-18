// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using CsCheck;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks the array that a generator's models hold their lists in so that an unchanged model is equal to the one before.</summary>
public sealed class EquatableArrayTests
{
    /// <summary>The most items an array in a fuzzer has.</summary>
    private const int MostItems = 6;

    /// <summary>The largest number an item has, so equal arrays turn up often.</summary>
    private const int MostValue = 3;

    /// <summary>The number between one and the largest.</summary>
    private const int Middle = 2;

    /// <summary>Verifies that arrays are equal when their items are, in the same order, and not otherwise.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Equals_FollowsTheItemsInOrder()
    {
        var one = new EquatableArray<int>([1, MostValue]);
        var same = new EquatableArray<int>([1, MostValue]);
        var reordered = new EquatableArray<int>([MostValue, 1]);
        var longer = new EquatableArray<int>([1, MostValue, 1]);

        await Assert.That(one.Equals(same)).IsTrue();
        await Assert.That(one == same).IsTrue();
        await Assert.That(one.Equals((object)same)).IsTrue();
        await Assert.That(one.GetHashCode()).IsEqualTo(same.GetHashCode());
        await Assert.That(one != reordered).IsTrue();
        await Assert.That(one.Equals(longer)).IsFalse();
        await Assert.That(one.Equals((object)"items")).IsFalse();
    }

    /// <summary>Verifies that an array made of nothing is an empty array, equal to one made of no items.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Default_IsEmptyAndEqualToNoItems()
    {
        var none = default(EquatableArray<int>);
        var empty = new EquatableArray<int>([]);

        await Assert.That(none.Length).IsEqualTo(0);
        await Assert.That(none).IsEqualTo(empty);
        await Assert.That(none.GetHashCode()).IsEqualTo(empty.GetHashCode());
        await Assert.That(new EquatableArray<int>([1]).Equals(none)).IsFalse();
        await Assert.That(none.ToArray()).IsEmpty();
        await Assert.That(() => none[0]).Throws<IndexOutOfRangeException>();
    }

    /// <summary>Verifies that an array is read by place and by walking through it, in either way of walking.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Items_AreReadByPlaceAndByWalking()
    {
        var array = new EquatableArray<int>([1, Middle, MostValue]);
        var walked = new List<int>();
        foreach (int item in (IEnumerable)array)
        {
            walked.Add(item);
        }

        await Assert.That(array.Length).IsEqualTo(MostValue);
        await Assert.That(array[1]).IsEqualTo(Middle);
        await Assert.That(array.ToArray()).IsEquivalentTo([1, Middle, MostValue]);
        await Assert.That(walked).IsEquivalentTo([1, Middle, MostValue]);
    }

    /// <summary>Fuzzes equality: two arrays are equal exactly when their items are, and equal arrays have the same hash.</summary>
    [Test]
    [Category("Fuzz")]
    public void Equals_AnyArrays_MatchTheirItems()
    {
        var items = Gen.Int[0, MostValue].Array[0, MostItems];
        Gen.Select(items, items).Sample(
            static (left, right) =>
            {
                var one = new EquatableArray<int>(left);
                var other = new EquatableArray<int>(right);
                var same = left.AsSpan().SequenceEqual(right);
                if (one.Equals(other) != same || (one == other) != same || (one != other) == same || (same && one.GetHashCode() != other.GetHashCode()))
                {
                    throw new InvalidOperationException("Equality does not follow the items.");
                }
            },
            iter: FuzzCounts.Iterations);
    }
}
