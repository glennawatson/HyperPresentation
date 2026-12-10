// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Diagnostics;
using HyperPresentation.Testing;
using Microsoft.Extensions.Logging;
using TUnit.Assertions.Enums;

namespace HyperPresentation.Core.Tests;

/// <summary>Checks the messages the UI layers write to the logger an app gives them.</summary>
public sealed class LogMessagesTests
{
    /// <summary>The number of the message that something failed.</summary>
    private const int FailedId = 1;

    /// <summary>The number of the message that a signal ended with a failure.</summary>
    private const int SignalFailedId = 2;

    /// <summary>The number of the message that the UI carried on from a problem.</summary>
    private const int CarriedOnId = 3;

    /// <summary>Verifies that each message is written at its level with its number, its words and its failure.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Messages_AreWrittenWithTheirLevelAndFailure()
    {
        var logger = new RecordingLogger();
        var failure = new InvalidOperationException("A test failure.");

        LogMessages.Failed(logger, failure, "Drawing the page");
        LogMessages.SignalFailures(logger)(failure);
        LogMessages.CarriedOn(logger, null, "The bus was not there.");
        var entries = logger.Entries;

        LoggedEntry[] expected =
        [
            new(LogLevel.Error, FailedId, "Drawing the page failed.", failure),
            new(LogLevel.Error, SignalFailedId, "A signal ended with a failure.", failure),
            new(LogLevel.Warning, CarriedOnId, "The bus was not there.", null),
        ];

        await Assert.That(entries).IsEquivalentTo(expected, CollectionOrdering.Matching);
    }

    /// <summary>Verifies that a handler cannot be made without a logger to write to.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SignalFailures_NeedsALogger() =>
        await Assert.That(static () => LogMessages.SignalFailures(null!)).Throws<ArgumentNullException>();
}
