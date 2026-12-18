// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Rendering.Metal;

/// <summary>Makes the buffers <see cref="GrowableBuffer"/> swaps in. A struct implements it so the call is not virtual.</summary>
/// <typeparam name="TBuffer">The type of the buffer.</typeparam>
public interface IBufferFactory<out TBuffer>
    where TBuffer : class
{
    /// <summary>Makes a buffer for a number of vertices.</summary>
    /// <param name="capacity">The number of vertices the buffer must hold.</param>
    /// <returns>The buffer, or <see langword="null"/> when the GPU made none.</returns>
    TBuffer? Create(int capacity);
}
