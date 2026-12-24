// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperCodecs.Platform.Audio;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Platform.Media;

/// <summary>A HyperCodecs system sound output, seen as the sound output the media player plays through.</summary>
/// <param name="output">The system's output, which this owns.</param>
[DebuggerDisplay("SystemAudioOutput: available {IsAvailable}")]
public sealed class SystemAudioOutput(IStreamingAudioOutput output) : IAudioOutput
{
    /// <inheritdoc/>
    public bool IsAvailable
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => output.IsAvailable;
    }

    /// <inheritdoc/>
    public TimeSpan Latency
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => output.Latency;
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Start(int sampleRate, int channels) => output.Start(sampleRate, channels);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Write(ReadOnlySpan<float> samples, CancellationToken cancellationToken) => output.Write(samples, cancellationToken);

    /// <summary>Has room at once: the system's write waits by itself, on the thread the player gives it.</summary>
    /// <param name="cancellationToken">Not used, as nothing waits.</param>
    /// <returns>A completed task.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ValueTask WaitForRoomAsync(CancellationToken cancellationToken) => ValueTask.CompletedTask;

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Flush() => output.Flush();

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Close() => output.Close();

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => output.Dispose();
}
