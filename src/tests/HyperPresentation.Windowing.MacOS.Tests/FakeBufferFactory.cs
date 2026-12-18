// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Metal;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Makes <see cref="FakeBuffer"/> values, or fails the way the GPU can.</summary>
/// <param name="Log">Where the buffers log.</param>
internal readonly record struct FakeBufferFactory(BufferLog Log) : IBufferFactory<FakeBuffer>
{
    /// <summary>Gets a value indicating whether the factory throws instead of making a buffer.</summary>
    internal bool Throws { get; init; }

    /// <summary>Gets a value indicating whether the factory answers nothing, as Metal does when it cannot make a buffer.</summary>
    internal bool Fails { get; init; }

    /// <inheritdoc/>
    public FakeBuffer? Create(int capacity)
    {
        if (Throws)
        {
            throw new InvalidOperationException("The GPU is out of memory.");
        }

        if (Fails)
        {
            return null;
        }

        Log.Events.Add($"create {capacity}");
        return new(Log, capacity);
    }
}
