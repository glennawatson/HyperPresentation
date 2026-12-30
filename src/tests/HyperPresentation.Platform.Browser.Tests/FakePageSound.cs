// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Platform.Browser.Tests;

/// <summary>A stream of sound with no page, which notes each call it is given and answers with what a test scripts.</summary>
internal sealed class FakePageSound : IPageSound
{
    /// <summary>The answers to the next reads of what is queued, in order. The last one is given again once the rest are used.</summary>
    private readonly Queue<double> _queued = [];

    /// <inheritdoc/>
    public bool IsAvailable { get; set; } = true;

    /// <inheritdoc/>
    public double Queued
    {
        get
        {
            QueuedReads++;
            field = _queued.Count > 0 ? _queued.Dequeue() : field;
            return field;
        }
    }

    /// <inheritdoc/>
    public double Delay { get; set; }

    /// <summary>Gets the calls so far, each as its name and arguments.</summary>
    public List<string> Calls { get; } = [];

    /// <summary>Gets the number of times what is queued was read.</summary>
    public int QueuedReads { get; private set; }

    /// <summary>Gets or sets a value indicating whether the stream opens.</summary>
    public bool StartsOk { get; set; } = true;

    /// <summary>Gets or sets what completes when the device is awake, which it is at once unless a test says otherwise.</summary>
    public Task Awake { get; set; } = Task.CompletedTask;

    /// <summary>Gets a value indicating whether the stream was disposed.</summary>
    public bool IsDisposed { get; private set; }

    /// <inheritdoc/>
    public bool Start(int sampleRate, int channels)
    {
        Calls.Add($"start {sampleRate} {channels}");
        return StartsOk;
    }

    /// <inheritdoc/>
    public Task WaitUntilAwakeAsync()
    {
        Calls.Add("awake");
        return Awake;
    }

    /// <inheritdoc/>
    public void Write(ReadOnlySpan<float> samples) => Calls.Add($"write {samples.Length}");

    /// <inheritdoc/>
    public void Flush() => Calls.Add("flush");

    /// <inheritdoc/>
    public void Close() => Calls.Add("close");

    /// <inheritdoc/>
    public void Dispose() => IsDisposed = true;

    /// <summary>Scripts the answers to the next reads of what is queued.</summary>
    /// <param name="seconds">The answers, in order.</param>
    internal void Queue(params ReadOnlySpan<double> seconds)
    {
        foreach (var second in seconds)
        {
            _queued.Enqueue(second);
        }
    }
}
