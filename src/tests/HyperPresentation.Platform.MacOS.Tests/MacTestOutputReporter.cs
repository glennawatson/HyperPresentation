// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if APPKIT_TEST_HOST
using System.Globalization;
using Microsoft.Testing.Platform.Extensions;
using Microsoft.Testing.Platform.Extensions.Messages;

namespace HyperPresentation.Platform.MacOS.Tests;

/// <summary>Writes each finished test and the totals in the form the macOS SDK's launcher reads from the app's output.</summary>
/// <param name="output">The app's output.</param>
internal sealed class MacTestOutputReporter(TextWriter output) : IDataConsumer
{
    /// <summary>The start of a line that sets one of the run's results.</summary>
    private const string ResultPrefix = "TEST_RESULT: ";

    /// <summary>The data this reporter reads.</summary>
    private static readonly Type[] ConsumedTypes = [typeof(TestNodeUpdateMessage)];

    /// <summary>The number of passed tests.</summary>
    private int _passed;

    /// <summary>The number of failed tests.</summary>
    private int _failed;

    /// <summary>The number of skipped tests.</summary>
    private int _skipped;

    /// <inheritdoc/>
    public Type[] DataTypesConsumed => ConsumedTypes;

    /// <inheritdoc/>
    public string Uid => nameof(MacTestOutputReporter);

    /// <inheritdoc/>
    public string Version => "1.0.0";

    /// <inheritdoc/>
    public string DisplayName => "macOS launcher output reporter";

    /// <inheritdoc/>
    public string Description => "Writes test results in the form the macOS SDK's launcher reads.";

    /// <inheritdoc/>
    public Task<bool> IsEnabledAsync() => Task.FromResult(true);

    /// <inheritdoc/>
    public Task ConsumeAsync(IDataProducer dataProducer, IData value, CancellationToken cancellationToken)
    {
        if (value is TestNodeUpdateMessage message)
        {
            Report(message.TestNode);
        }

        return Task.CompletedTask;
    }

    /// <summary>Writes the totals once the run has finished.</summary>
    internal void WriteTotals()
    {
        WriteResult("passed", Volatile.Read(ref _passed).ToString(CultureInfo.InvariantCulture));
        WriteResult("failed", Volatile.Read(ref _failed).ToString(CultureInfo.InvariantCulture));
        WriteResult("skipped", Volatile.Read(ref _skipped).ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>Writes why the run failed to start.</summary>
    /// <param name="message">The failure.</param>
    internal void WriteError(string message) => WriteResult("error", message.ReplaceLineEndings(" "));

    /// <summary>Writes one result line.</summary>
    /// <param name="key">The result's name.</param>
    /// <param name="value">The result's value.</param>
    private void WriteResult(string key, string value) => output.WriteLine($"{ResultPrefix}{key}={value}");

    /// <summary>Counts a finished test and writes its line.</summary>
    /// <param name="node">The test node.</param>
    private void Report(TestNode node)
    {
        var tag = node.Properties.SingleOrDefault<TestNodeStateProperty>() switch
        {
            null or DiscoveredTestNodeStateProperty or InProgressTestNodeStateProperty => null,
            PassedTestNodeStateProperty => "[PASSED] ",
            SkippedTestNodeStateProperty => "[SKIPPED] ",

            // Failed, error, timeout and cancellation all finish the test without passing it.
            _ => "[FAILED] ",
        };
        if (tag is null)
        {
            return;
        }

        _ = tag switch
        {
            "[PASSED] " => Interlocked.Increment(ref _passed),
            "[SKIPPED] " => Interlocked.Increment(ref _skipped),
            _ => Interlocked.Increment(ref _failed),
        };
        output.WriteLine($"{tag}{node.DisplayName}");
    }
}
#endif
