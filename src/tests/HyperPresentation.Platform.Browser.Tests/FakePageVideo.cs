// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Platform.Browser.Tests;

/// <summary>A browser's video decoder a test drives: it says what it was asked, and has a picture arrive when the test says so.</summary>
internal sealed class FakePageVideo : IPageVideo
{
    /// <summary>The pictures that arrived and were not taken.</summary>
    private readonly Queue<BrowserPicture> _arrived = [];

    /// <summary>Gets or sets a value indicating whether the browser says it can decode the video.</summary>
    public bool IsSupported { get; set; } = true;

    /// <inheritdoc/>
    public int OnTheWay { get; set; }

    /// <inheritdoc/>
    public string Failure { get; set; } = string.Empty;

    /// <summary>Gets what the decoder was asked, in order.</summary>
    public List<string> Calls { get; } = [];

    /// <summary>Gets or sets what happens while a picture is waited for, which is where a real page's pictures arrive.</summary>
    public Action? Waited { get; set; }

    /// <summary>Gets a value indicating whether the decoder was let go.</summary>
    public bool IsDisposed { get; private set; }

    /// <inheritdoc/>
    public Task<bool> SupportedAsync() => Task.FromResult(IsSupported);

    /// <inheritdoc/>
    public void Decode(ReadOnlySpan<byte> data, double time, bool isKey)
    {
        Calls.Add($"decode {data.Length} {time} {isKey}");
        OnTheWay++;
    }

    /// <inheritdoc/>
    public bool TryNext(out BrowserPicture picture) => _arrived.TryDequeue(out picture);

    /// <inheritdoc/>
    public void Copy(int id, Span<byte> pixels)
    {
        Calls.Add($"copy {id}");
        pixels.Fill((byte)id);
    }

    /// <inheritdoc/>
    public void Drop(int id) => Calls.Add($"drop {id}");

    /// <inheritdoc/>
    public Task WaitForPictureAsync()
    {
        Calls.Add("wait");
        Waited?.Invoke();
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task FinishAsync()
    {
        Calls.Add("finish");
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public void Reset() => Calls.Add("reset");

    /// <inheritdoc/>
    public void Dispose() => IsDisposed = true;

    /// <summary>Has a picture arrive.</summary>
    /// <param name="picture">The picture.</param>
    internal void Arrive(BrowserPicture picture)
    {
        _arrived.Enqueue(picture);
        OnTheWay = Math.Max(0, OnTheWay - 1);
    }
}
