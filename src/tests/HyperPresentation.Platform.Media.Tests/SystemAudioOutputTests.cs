// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;

namespace HyperPresentation.Platform.Media.Tests;

/// <summary>Checks that <see cref="SystemAudioOutput"/> hands every call to the system output it wraps.</summary>
public sealed class SystemAudioOutputTests
{
    /// <summary>The most samples a fuzzed write holds.</summary>
    private const int MostSamples = 512;

    /// <summary>The sample rate the fuzzed output starts at.</summary>
    private const int Rate = 48_000;

    /// <summary>The channels the fuzzed output starts with.</summary>
    private const int Channels = 2;

    /// <summary>Verifies that the state and the delay are the system output's.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Properties_AreTheSystemOutputs()
    {
        using var output = new SystemAudioOutput(new RecordingStreamingOutput());

        await Assert.That(output.IsAvailable).IsTrue();
        await Assert.That(output.Latency).IsEqualTo(RecordingStreamingOutput.ReportedLatency);
    }

    /// <summary>Verifies that there is room at once, with nothing asked of the system output: its write is what waits.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WaitForRoomAsync_HasRoomAtOnce()
    {
        var inner = new RecordingStreamingOutput();
        using var output = new SystemAudioOutput(inner);

        var room = output.WaitForRoomAsync(CancellationToken.None);

        await Assert.That(room.IsCompletedSuccessfully).IsTrue();
        await Assert.That(inner.Calls).IsEmpty();
    }

    /// <summary>Verifies that any run of calls reaches the system output in the same order with the same sizes.</summary>
    [Test]
    public void AnyCalls_ReachTheSystemOutputInOrder() =>
        Gen.Int[1, MostSamples].Array[0, 8].Sample(
            static sizes =>
            {
                var inner = new RecordingStreamingOutput();
                var output = new SystemAudioOutput(inner);
                var expected = new List<string> { $"Start {Rate} {Channels}" };
                _ = output.Start(Rate, Channels);
                foreach (var size in sizes)
                {
                    _ = output.Write(new float[size], CancellationToken.None);
                    expected.Add($"Write {size}");
                }

                output.Flush();
                output.Close();
                output.Dispose();
                expected.AddRange(["Flush", "Close", "Dispose"]);
                return inner.Calls.SequenceEqual(expected);
            },
            iter: FuzzCounts.Iterations);
}
