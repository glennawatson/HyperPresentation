// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.JavaScript;

namespace HyperPresentation.Platform.Browser;

/// <summary>
/// A stream of the page's sound. It only passes each call to the page, so it has nothing a test outside a browser can run: the
/// tests that run in a browser cover it, and the output's logic is tested with a stream of their own.
/// </summary>
[ExcludeFromCodeCoverage]
[DebuggerDisplay("PageSound")]
public sealed class PageSound : IPageSound
{
    /// <summary>The stream's state in the page.</summary>
    private readonly JSObject _sound = NativeMethods.SoundOpen();

    /// <summary>One once the stream is disposed.</summary>
    private int _disposed;

    /// <inheritdoc/>
    public bool IsAvailable
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => NativeMethods.SoundAvailable();
    }

    /// <inheritdoc/>
    public double Queued
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => NativeMethods.SoundQueued(_sound);
    }

    /// <inheritdoc/>
    public double Delay
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => NativeMethods.SoundDelay(_sound);
    }

    /// <summary>Makes a stream of the page's sound, which plays nothing until it is started.</summary>
    /// <returns>The stream, which the caller owns.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IPageSound Open() => new PageSound();

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Start(int sampleRate, int channels) => NativeMethods.SoundStart(_sound, sampleRate, channels);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task WaitUntilAwakeAsync() => NativeMethods.SoundReadyAsync(_sound);

    /// <inheritdoc/>
    public void Write(ReadOnlySpan<float> samples)
    {
        // The page reads the samples as bytes, which is the one view of memory it is handed without a copy on the way.
        var bytes = MemoryMarshal.AsBytes(samples);
        NativeMethods.SoundWrite(_sound, MemoryMarshal.CreateSpan(ref MemoryMarshal.GetReference(bytes), bytes.Length));
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Flush() => NativeMethods.SoundFlush(_sound);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Close() => NativeMethods.SoundClose(_sound);

    /// <inheritdoc/>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        NativeMethods.SoundClose(_sound);
        _sound.Dispose();
    }
}
