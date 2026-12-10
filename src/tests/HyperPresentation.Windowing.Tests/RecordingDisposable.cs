// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Tests;

/// <summary>A resource that records whether it was disposed.</summary>
internal sealed class RecordingDisposable : IDisposable
{
    /// <summary>Gets a value indicating whether the resource was disposed.</summary>
    internal bool IsDisposed { get; private set; }

    /// <inheritdoc/>
    public void Dispose() => IsDisposed = true;
}
