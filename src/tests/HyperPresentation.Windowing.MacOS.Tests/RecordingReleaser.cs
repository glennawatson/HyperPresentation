// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.MacOS.Cocoa;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Records the handles a scope gives back, in order.</summary>
/// <param name="released">The list the handles are added to.</param>
internal sealed class RecordingReleaser(List<nint> released) : IHandleReleaser
{
    /// <inheritdoc/>
    public void Release(nint handle) => released.Add(handle);
}
