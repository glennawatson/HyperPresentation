// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Platform.Browser;

/// <summary>
/// The sound output of a page. A browser's sound takes what it is given at once and plays it in turn, and a page's one thread may
/// never wait inside a call, so a write never waits: the player waits for room between writes instead, which keeps it only a
/// fraction of a second ahead of what is heard.
/// </summary>
/// <param name="page">The page's stream, which this owns.</param>
/// <param name="time">The clock the waits for room run on.</param>
[DebuggerDisplay("BrowserAudioOutput: started {_started}")]
public sealed class BrowserAudioOutput(IPageSound page, TimeProvider time) : IAudioOutput
{
    /// <summary>The seconds of unheard sound above which there is no room for more.</summary>
    private const double Full = 0.2;

    /// <summary>The seconds of unheard sound a wait for room ends at, so the next few writes need no wait.</summary>
    private const double Roomy = 0.1;

    /// <summary>The longest one wait for room, in seconds, after which the page is asked again.</summary>
    private const double LongestWait = 1;

    /// <summary>The most seconds of unheard sound a page is believed to hold.</summary>
    private const double LongestQueue = 3600;

    /// <summary>Whether the stream is open.</summary>
    private bool _started;

    /// <summary>Whether the open stream's device was waited for.</summary>
    private bool _awake;

    /// <inheritdoc/>
    public bool IsAvailable
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => page.IsAvailable;
    }

    /// <inheritdoc/>
    public TimeSpan Latency => _started ? TimeSpan.FromSeconds(Seconds(page.Queued) + Seconds(page.Delay)) : TimeSpan.Zero;

    /// <inheritdoc/>
    public bool Start(int sampleRate, int channels)
    {
        if (sampleRate <= 0 || channels <= 0)
        {
            return false;
        }

        _started = page.Start(sampleRate, channels);
        _awake = false;
        return _started;
    }

    /// <inheritdoc/>
    public async ValueTask WaitForRoomAsync(CancellationToken cancellationToken)
    {
        if (_started && !_awake)
        {
            // Sound given to a device that is still waking is lost, so the first sound of a stream waits for it.
            _awake = true;
            await page.WaitUntilAwakeAsync().WaitAsync(cancellationToken).ConfigureAwait(false);
        }

        for (var queued = Queued(); queued > Full; queued = Queued())
        {
            // What is queued is heard at the speed of the clock, so the wait is known and nothing is polled.
            await Task.Delay(TimeSpan.FromSeconds(Math.Min(queued - Roomy, LongestWait)), time, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <inheritdoc/>
    public bool Write(ReadOnlySpan<float> samples, CancellationToken cancellationToken)
    {
        if (!_started || cancellationToken.IsCancellationRequested)
        {
            return false;
        }

        page.Write(samples);
        return true;
    }

    /// <inheritdoc/>
    public void Flush()
    {
        if (_started)
        {
            page.Flush();
        }
    }

    /// <inheritdoc/>
    public void Close()
    {
        if (!_started)
        {
            return;
        }

        _started = false;
        page.Close();
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => page.Dispose();

    /// <summary>Reads a time the page gives as seconds a time span can hold: nothing for what is not a time, and no more than the longest.</summary>
    /// <param name="seconds">What the page gave.</param>
    /// <returns>The seconds, from nothing to the longest.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static double Seconds(double seconds) => double.IsNaN(seconds) ? 0 : Math.Clamp(seconds, 0, LongestQueue);

    /// <summary>Gets the seconds of unheard sound of an open stream.</summary>
    /// <returns>The seconds, or nothing for a stream that is not open.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private double Queued() => _started ? Seconds(page.Queued) : 0;
}
