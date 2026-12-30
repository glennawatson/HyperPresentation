// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Plays a continuous stream of sound, such as the sound of a video. The caller writes interleaved 32-bit float samples from one
/// thread; a write waits while the device has enough sound buffered, so the caller stays a little ahead of what is heard.
/// </summary>
public interface IAudioOutput : IDisposable
{
    /// <summary>Gets a value indicating whether sound can be played on this computer.</summary>
    bool IsAvailable { get; }

    /// <summary>Gets how long the sound written so far takes to be heard, which the player subtracts from its clock so the picture matches what is heard.</summary>
    TimeSpan Latency { get; }

    /// <summary>Opens a stream.</summary>
    /// <param name="sampleRate">The samples each second for each channel.</param>
    /// <param name="channels">The number of channels.</param>
    /// <returns><see langword="true"/> when the stream is open.</returns>
    bool Start(int sampleRate, int channels);

    /// <summary>
    /// Waits until the device has room for more sound, without holding the thread. An output whose <see cref="Write"/> waits by
    /// itself has room at once; one on a host with a single thread, where nothing may wait, makes its caller wait here instead.
    /// </summary>
    /// <param name="cancellationToken">Stops waiting.</param>
    /// <returns>A task that completes when there is room.</returns>
    ValueTask WaitForRoomAsync(CancellationToken cancellationToken);

    /// <summary>Writes samples, waiting while the device is full.</summary>
    /// <param name="samples">Interleaved samples, one for each channel in turn.</param>
    /// <param name="cancellationToken">Stops waiting; the samples are then dropped.</param>
    /// <returns><see langword="true"/> when the samples were accepted.</returns>
    bool Write(ReadOnlySpan<float> samples, CancellationToken cancellationToken);

    /// <summary>Throws away the sound that has not been heard yet.</summary>
    void Flush();

    /// <summary>Closes the stream.</summary>
    void Close();
}
