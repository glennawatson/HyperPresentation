// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Rendering.Metal;

/// <summary>Chooses how the first pass of a frame starts.</summary>
public static class FirstPassClear
{
    /// <summary>The colour of a pass that starts clear and has no colour asked for: fully transparent.</summary>
    /// <remarks>Internal: as a public const it would be copied into callers.</remarks>
    internal const uint Transparent = 0;

    /// <summary>
    /// Gets the colour the first pass of a frame starts from. A drawable from a CAMetalLayer is one of a pool of textures
    /// (https://developer.apple.com/documentation/quartzcore/cametallayer/nextdrawable()), so it does not hold the last frame, and
    /// loading it reads a stale image from memory, which Apple calls "significantly slower" than clearing
    /// (https://developer.apple.com/documentation/metal/setting-load-and-store-actions). A frame that asks for no clear therefore
    /// clears to transparent. The texture of a device with no layer is the same one every frame, so it keeps its contents.
    /// </summary>
    /// <param name="targetIsDrawable">Whether the frame is drawn into a drawable of a layer.</param>
    /// <param name="frameClear">The colour the frame clears to as 0xAARRGGBB, or <see langword="null"/> for none.</param>
    /// <returns>The colour to clear to, or <see langword="null"/> to keep what the target holds.</returns>
    public static uint? Of(bool targetIsDrawable, uint? frameClear) => frameClear ?? (targetIsDrawable ? Transparent : null);
}
