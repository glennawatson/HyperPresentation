// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Rendering.Metal;

/// <summary>
/// What <see cref="FrameRing"/> asks of a submitted command buffer: whether the GPU finished it, a wait for it, and a hold on it so
/// the handle outlives the autorelease pool of the frame that made it. A struct implements it so the calls are not virtual.
/// </summary>
public interface ICommandFences
{
    /// <summary>Tells whether the GPU is done with a command buffer, which is so for a buffer that completed and for one that failed.</summary>
    /// <param name="commands">The handle of the command buffer.</param>
    /// <returns><see langword="true"/> when the GPU will not touch the buffer's resources again.</returns>
    bool IsFinished(nint commands);

    /// <summary>Blocks the thread until the GPU is done with a command buffer.</summary>
    /// <param name="commands">The handle of the command buffer.</param>
    void WaitUntilFinished(nint commands);

    /// <summary>Takes a hold on a command buffer, which <see cref="Release"/> gives back.</summary>
    /// <param name="commands">The handle of the command buffer.</param>
    void Retain(nint commands);

    /// <summary>Gives back the hold <see cref="Retain"/> took.</summary>
    /// <param name="commands">The handle of the command buffer.</param>
    void Release(nint commands);

    /// <summary>Gets whether a finished command buffer failed because the GPU is gone.</summary>
    /// <param name="commands">The handle of the command buffer.</param>
    /// <returns><see langword="true"/> when the device is lost.</returns>
    bool FoundDeviceLost(nint commands) => false;
}
