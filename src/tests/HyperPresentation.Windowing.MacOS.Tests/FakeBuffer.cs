// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Tests;

/// <summary>A stand-in vertex buffer that logs when it is disposed.</summary>
internal sealed class FakeBuffer : IDisposable
{
    /// <summary>Where the buffer logs.</summary>
    private readonly BufferLog _log;

    /// <summary>Initializes a new instance of the <see cref="FakeBuffer"/> class.</summary>
    /// <param name="log">Where the buffer logs.</param>
    /// <param name="capacity">The vertices the buffer holds.</param>
    internal FakeBuffer(BufferLog log, int capacity)
    {
        _log = log;
        Capacity = capacity;
        log.Live++;
    }

    /// <summary>Gets the vertices the buffer holds.</summary>
    internal int Capacity { get; }

    /// <inheritdoc/>
    public void Dispose()
    {
        _log.Events.Add($"dispose {Capacity}");
        _log.Live--;
    }
}
