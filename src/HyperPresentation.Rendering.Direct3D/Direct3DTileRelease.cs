// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Direct3D.Interop;

namespace HyperPresentation.Rendering.Direct3D;

/// <summary>Releases a tile's texture once nothing draws it.</summary>
internal static class Direct3DTileRelease
{
    /// <summary>Puts GPU objects taken from the tile on their backend's retired queue. Each was taken by an exchange, so it goes once.</summary>
    /// <param name="resources">The objects, or <see langword="null"/>.</param>
    internal static void Retire(TileResources? resources)
    {
        if (resources is not null)
        {
            resources.Retired.Enqueue(new(Direct3DObjectHandle.OrNone(resources.Texture), Direct3DObjectHandle.OrNone(resources.View)));
        }
    }
}
