// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperCodecs.Platform.Audio;

namespace HyperPresentation.Platform.Media.Tests;

/// <summary>A system sound output that writes down what it was asked.</summary>
[DebuggerDisplay("RecordingStreamingOutput: {Calls.Count} calls")]
internal sealed class RecordingStreamingOutput : IStreamingAudioOutput
{
    /// <summary>The delay the output reports.</summary>
    internal static readonly TimeSpan ReportedLatency = TimeSpan.FromMilliseconds(40);

    /// <inheritdoc/>
    public bool IsAvailable => true;

    /// <inheritdoc/>
    public TimeSpan Latency => ReportedLatency;

    /// <summary>Gets the calls made, in order.</summary>
    internal List<string> Calls { get; } = [];

    /// <inheritdoc/>
    public bool Start(int sampleRate, int channels)
    {
        Calls.Add($"Start {sampleRate} {channels}");
        return true;
    }

    /// <inheritdoc/>
    public bool Write(ReadOnlySpan<float> samples, CancellationToken cancellationToken)
    {
        Calls.Add($"Write {samples.Length}");
        return true;
    }

    /// <inheritdoc/>
    public void Flush() => Calls.Add("Flush");

    /// <inheritdoc/>
    public void Close() => Calls.Add("Close");

    /// <inheritdoc/>
    public void Dispose() => Calls.Add("Dispose");
}
