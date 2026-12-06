// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Tests;

/// <summary>Counts the times it is disposed.</summary>
[DebuggerDisplay("CountingDisposable: disposed {Disposals} times")]
internal sealed class CountingDisposable : IDisposable
{
    /// <summary>Gets the number of times it was disposed.</summary>
    internal int Disposals { get; private set; }

    /// <inheritdoc/>
    public void Dispose() => Disposals++;
}
