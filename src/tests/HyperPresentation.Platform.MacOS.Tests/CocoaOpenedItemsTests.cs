// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.MacOS.Cocoa;
using ReactiveUI.Primitives;

namespace HyperPresentation.Platform.MacOS.Tests;

/// <summary>The files and links macOS asks the application to open.</summary>
public sealed class CocoaOpenedItemsTests
{
    /// <summary>A file in a batch.</summary>
    private const string FirstFile = "/a.pdf";

    /// <summary>Another file in a batch.</summary>
    private const string SecondFile = "/b.pdf";

    /// <summary>Verifies that a batch that came before any subscriber is given to the first one, once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EarlyBatch_GoesToTheFirstSubscriberOnly()
    {
        var items = new CocoaOpenedItems();
        items.Add([FirstFile]);
        List<string[]> first = [];
        List<string[]> second = [];

        using var one = items.Subscribe(first.Add);
        using var two = items.Subscribe(second.Add);

        await Assert.That(first.Count).IsEqualTo(1);
        await Assert.That(first[0]).IsEquivalentTo([FirstFile]);
        await Assert.That(second).IsEmpty();
    }

    /// <summary>Verifies that later batches go to every subscriber and an empty batch to none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LaterBatches_GoToEverySubscriber()
    {
        var items = new CocoaOpenedItems();
        List<string[]> first = [];
        List<string[]> second = [];
        using var one = items.Subscribe(first.Add);
        using var two = items.Subscribe(second.Add);

        items.Add(["sample:page/1", SecondFile]);
        items.Add([]);

        await Assert.That(first.Count).IsEqualTo(1);
        await Assert.That(second.Count).IsEqualTo(1);
        await Assert.That(first[0]).IsEquivalentTo(["sample:page/1", SecondFile]);
    }

    /// <summary>Verifies that a subscriber that left hears nothing more.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DisposedSubscription_HearsNothingMore()
    {
        var items = new CocoaOpenedItems();
        List<string[]> heard = [];
        var subscription = items.Subscribe(heard.Add);

        items.Add([FirstFile]);
        subscription.Dispose();
        items.Add([SecondFile]);

        await Assert.That(heard.Count).IsEqualTo(1);
    }

    /// <summary>Verifies that missing arguments are refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MissingArguments_AreRefused()
    {
        var items = new CocoaOpenedItems();

        await Assert.That(() => items.Add(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => items.Subscribe(null!)).Throws<ArgumentNullException>();
    }
}
