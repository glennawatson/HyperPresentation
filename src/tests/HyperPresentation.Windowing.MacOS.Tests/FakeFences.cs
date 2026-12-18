// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Metal;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Asks a <see cref="FakeGpu"/> what the frame ring asks the real GPU.</summary>
/// <param name="Gpu">The stand-in GPU.</param>
internal readonly record struct FakeFences(FakeGpu Gpu) : ICommandFences
{
    /// <inheritdoc/>
    public bool IsFinished(nint commands) => Gpu.IsFinished(commands);

    /// <inheritdoc/>
    public void WaitUntilFinished(nint commands) => Gpu.Wait(commands);

    /// <inheritdoc/>
    public void Retain(nint commands) => Gpu.Retain(commands);

    /// <inheritdoc/>
    public void Release(nint commands) => Gpu.Release(commands);

    /// <inheritdoc/>
    public bool FoundDeviceLost(nint commands) => Gpu.FoundDeviceLost(commands);
}
