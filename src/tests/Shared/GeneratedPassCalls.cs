// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Layout;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Testing;

/// <summary>Makes calls on a GPU backend's frame pass from generated numbers, for the fuzz tests of each backend.</summary>
internal static class GeneratedPassCalls
{
    /// <summary>The largest side of a frame the calls are placed around.</summary>
    internal const int MostSide = 32;

    /// <summary>The kinds of call a pass takes.</summary>
    private const int CallKinds = 6;

    /// <summary>How far above the frame's corner a call may start.</summary>
    private const int CallOffset = 8;

    /// <summary>Makes one call on a pass: a fill, a tile, an opacity or a clip, chosen by a number.</summary>
    /// <param name="pass">The pass.</param>
    /// <param name="tile">A tile of the pass's backend.</param>
    /// <param name="call">The number.</param>
    internal static void Make(IFramePass pass, IRenderSurface tile, uint call)
    {
        var at = (double)(call % MostSide) - CallOffset;
        var area = new LayoutRect(at, at, call % MostSide, call % MostSide);
        switch (call % CallKinds)
        {
            case 0:
            {
                pass.FillRect(area, call);
                break;
            }

            case 1:
            {
                pass.DrawSurface(tile, area, call > int.MaxValue);
                break;
            }

            case CallKinds - 1:
            {
                pass.SetOpacity(at / MostSide);
                break;
            }

            default:
            {
                pass.SetClip(area);
                break;
            }
        }
    }

    /// <summary>Tells whether a pass refuses to draw a surface that no backend of its kind made.</summary>
    /// <param name="pass">The pass.</param>
    /// <returns>Whether it refuses.</returns>
    internal static bool RefusesForeignSurface(IFramePass pass)
    {
        using var foreign = new ForeignSurface();
        try
        {
            pass.DrawSurface(foreign, default, false);
            return false;
        }
        catch (ArgumentException)
        {
            return true;
        }
    }

    /// <summary>A surface no GPU backend made.</summary>
    private sealed class ForeignSurface : IRenderSurface
    {
        /// <inheritdoc/>
        public int Width => 1;

        /// <inheritdoc/>
        public int Height => 1;

        /// <inheritdoc/>
        public long ByteSize => sizeof(uint);

        /// <inheritdoc/>
        public bool Write<TState>(in TState state, SurfaceWriter<TState> writer) => false;

        /// <inheritdoc/>
        public void Dispose()
        {
            // There is nothing to free.
        }
    }
}
