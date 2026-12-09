// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Painting;

/// <summary>Narrows and puts back the clip a nested part draws inside.</summary>
internal static class Clipping
{
    /// <summary>Gets a box cut to the clip in force, or the whole box when no clip is in force.</summary>
    /// <param name="box">The box.</param>
    /// <param name="clip">The clip in force, or empty for none.</param>
    /// <returns>The part of the box to draw in.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static LayoutRect Within(in LayoutRect box, in LayoutRect clip) => clip.Width > 0 ? box.Intersect(clip) : box;

    /// <summary>Puts back the clip that was in force, or lifts the clip.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="clip">The clip, or empty for none.</param>
    internal static void Restore(IFramePass pass, in LayoutRect clip)
    {
        if (clip.Width > 0)
        {
            pass.SetClip(clip);
        }
        else
        {
            pass.ClearClip();
        }
    }
}
