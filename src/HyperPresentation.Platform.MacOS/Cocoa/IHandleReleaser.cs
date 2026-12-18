// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>
/// Gives back one hold on a native object. A sealed class implements it, so <see cref="OwnedHandles{TReleaser}"/> makes no virtual
/// call, and a window keeps one so a frame allocates nothing.
/// </summary>
public interface IHandleReleaser
{
    /// <summary>Gives back the hold on a native object, which is never 0.</summary>
    /// <param name="handle">The handle of the object.</param>
    void Release(nint handle);
}
