// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Platform.Browser;

/// <summary>
/// One stream of sound of the page. The page answers with the browser's own sound, which takes what it is given at once and
/// plays it in turn; a test answers with its own to see what an output asked for.
/// </summary>
public interface IPageSound : IDisposable
{
    /// <summary>Gets a value indicating whether the browser plays sound.</summary>
    bool IsAvailable { get; }

    /// <summary>Gets the seconds of written sound that have not been heard yet.</summary>
    double Queued { get; }

    /// <summary>Gets the seconds the browser and the device take to make a sound heard once its turn comes.</summary>
    double Delay { get; }

    /// <summary>Opens the stream.</summary>
    /// <param name="sampleRate">The samples each second for each channel.</param>
    /// <param name="channels">The number of channels.</param>
    /// <returns><see langword="true"/> when the stream is open.</returns>
    bool Start(int sampleRate, int channels);

    /// <summary>
    /// Waits until the open stream's device is awake. A browser wakes a new device a moment after it is made, and sound given
    /// before then is not heard. A browser that holds a page's sound back until a person uses the page never wakes it, so the
    /// wait ends by itself after a moment and the stream then plays unheard.
    /// </summary>
    /// <returns>A task that completes when sound can be given.</returns>
    Task WaitUntilAwakeAsync();

    /// <summary>Gives the page sound to play after what it already has. The page never waits.</summary>
    /// <param name="samples">Interleaved samples, one for each channel in turn.</param>
    void Write(ReadOnlySpan<float> samples);

    /// <summary>Throws away the sound that has not been heard yet.</summary>
    void Flush();

    /// <summary>Closes the stream.</summary>
    void Close();
}
