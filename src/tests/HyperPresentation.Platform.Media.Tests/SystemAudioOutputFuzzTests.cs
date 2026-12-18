// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperCodecs.Platform.Audio;

namespace HyperPresentation.Platform.Media.Tests;

/// <summary>Checks that the audio output of the system hands the state, the delay, the answers and every argument of the system's own output through unchanged, whatever they are.</summary>
public sealed class SystemAudioOutputFuzzTests
{
    /// <summary>The most samples a fuzzed write holds.</summary>
    private const int MostSamples = 64;

    /// <summary>The most milliseconds of delay generated.</summary>
    private const int MostDelay = 100_000;

    /// <summary>Verifies a system's output is wrapped in a sound output, and a system with none gives none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AudioOutputOf_WrapsAnOutputAndGivesNoneForNone()
    {
        using var wrapped = SystemMediaPlatform.AudioOutputOf(new ScriptedOutput(true, true, TimeSpan.Zero));

        await Assert.That(wrapped).IsTypeOf<SystemAudioOutput>();
        await Assert.That(SystemMediaPlatform.AudioOutputOf(null)).IsNull();
    }

    /// <summary>Fuzzes the properties: any state and delay of the system's output are the output's own.</summary>
    [Test]
    [Category("Fuzz")]
    public void Properties_AnyStateAndDelay_AreTheSystemOutputs() =>
        Gen.Select(Gen.Bool, Gen.Int[0, MostDelay]).Sample(
            static (available, milliseconds) =>
            {
                var latency = TimeSpan.FromMilliseconds(milliseconds);
                using var output = new SystemAudioOutput(new ScriptedOutput(available, true, latency));
                if (output.IsAvailable != available || output.Latency != latency)
                {
                    throw new InvalidOperationException("The state or the delay is not the system output's.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes starting and writing: any rate, channels and samples reach the system's output as given, and its answer comes back.</summary>
    [Test]
    [Category("Fuzz")]
    public void StartAndWrite_AnyArguments_ReachTheSystemOutputAndItsAnswerComesBack() =>
        Gen.Select(Gen.Int, Gen.Int, Gen.Float.Array[0, MostSamples], Gen.Bool).Sample(
            static (rate, channels, samples, answer) =>
            {
                var inner = new ScriptedOutput(true, answer, TimeSpan.Zero);
                using var output = new SystemAudioOutput(inner);
                using var source = new CancellationTokenSource();

                var started = output.Start(rate, channels);
                var written = output.Write(samples, source.Token);

                if (started != answer || written != answer || inner.Rate != rate || inner.Channels != channels || !inner.Samples.SequenceEqual(samples) || inner.Token != source.Token)
                {
                    throw new InvalidOperationException("The arguments or the answers were changed on the way.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>A system output that holds what it is given and answers as it is told.</summary>
    /// <param name="isAvailable">Whether it says it is available.</param>
    /// <param name="answer">What it answers to a start and a write.</param>
    /// <param name="latency">The delay it reports.</param>
    private sealed class ScriptedOutput(bool isAvailable, bool answer, TimeSpan latency) : IStreamingAudioOutput
    {
        /// <inheritdoc/>
        public bool IsAvailable { get; } = isAvailable;

        /// <inheritdoc/>
        public TimeSpan Latency { get; } = latency;

        /// <summary>Gets the rate it was started at.</summary>
        internal int Rate { get; private set; }

        /// <summary>Gets the channels it was started with.</summary>
        internal int Channels { get; private set; }

        /// <summary>Gets the samples it was last given.</summary>
        internal float[] Samples { get; private set; } = [];

        /// <summary>Gets the token it was last given.</summary>
        internal CancellationToken Token { get; private set; }

        /// <inheritdoc/>
        public bool Start(int sampleRate, int channels)
        {
            Rate = sampleRate;
            Channels = channels;
            return answer;
        }

        /// <inheritdoc/>
        public bool Write(ReadOnlySpan<float> samples, CancellationToken cancellationToken)
        {
            Samples = [.. samples];
            Token = cancellationToken;
            return answer;
        }

        /// <inheritdoc/>
        public void Flush()
        {
            // Nothing is held, so there is nothing to flush.
        }

        /// <inheritdoc/>
        public void Close()
        {
            // Nothing is open, so there is nothing to close.
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            // Nothing is held, so there is nothing to release.
        }
    }
}
