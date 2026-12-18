// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.Linux.Wayland;
using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Windowing.Rendering;
using WaylandNative = HyperPresentation.Platform.Linux.Wayland.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>What a dmabuf pool should hold.</summary>
internal sealed class DmabufPoolModel
{
    /// <summary>The first id the stand-in compositor gives a buffer.</summary>
    private const uint FirstBuffer = 10_000;

    /// <summary>The format code of the frames the dmabuf pool asks for.</summary>
    private const uint Xrgb8888 = 0x34325258;

    /// <summary>The most buffers a pool holds.</summary>
    private const int MostBuffers = 4;

    /// <summary>One more than the most frames given to a pool, so some are more than it holds.</summary>
    private const int FrameChoices = 6;

    /// <summary>The bytes in a row of one pixel.</summary>
    private const int Stride = 4;

    /// <summary>The events an object of the pool sends.</summary>
    private const int Events = 2;

    /// <summary>The object of each buffer's parameters that have not answered, or 0.</summary>
    private uint[] _waiting = [];

    /// <summary>The buffers made, or 0.</summary>
    private uint[] _made = [];

    /// <summary>Whether each buffer is being drawn into.</summary>
    private bool[] _busy = [];

    /// <summary>Whether any buffer could not be made.</summary>
    private bool _failed;

    /// <summary>The next buffer id.</summary>
    private uint _next = FirstBuffer;

    /// <summary>Makes one thing happen and checks the pool against what it should then hold.</summary>
    /// <param name="connection">The connection.</param>
    /// <param name="pool">The pool.</param>
    /// <param name="manager">The pool's manager object.</param>
    /// <param name="act">What happens.</param>
    /// <returns>Whether the pool behaved.</returns>
    internal bool Apply(WaylandConnection connection, WaylandDmabufPool pool, uint manager, PoolAct act)
    {
        switch (act.Kind)
        {
            case PoolStep.Frames:
            {
                Give(connection, pool, act.Pick);
                if (!HasTheFrameSize(pool))
                {
                    return false;
                }

                break;
            }

            case PoolStep.Created or PoolStep.Failed:
            {
                Answer(pool, act);
                break;
            }

            case PoolStep.Take:
            {
                var free = Free();
                if (pool.TakeFree() != free || (free >= 0 && pool.BufferId(free) != _made[free]))
                {
                    return false;
                }

                if (free >= 0)
                {
                    _busy[free] = true;
                }

                break;
            }

            case PoolStep.Done:
            {
                Return(pool, act.Pick);
                break;
            }

            case PoolStep.Release:
            {
                pool.Release();
                Forget();
                break;
            }

            case PoolStep.Format:
            {
                _ = Send(pool, manager, act.Pick % Events, Xrgb8888, 0, 0);
                break;
            }

            default:
            {
                if (Send(pool, uint.MaxValue - (uint)act.Pick, act.Pick % Events, 0) != DmabufEvent.None)
                {
                    return false;
                }

                break;
            }
        }

        return pool.IsSettled == Array.TrueForAll(_waiting, static id => id == 0) && pool.HasFailed == _failed;
    }

    /// <summary>Gives the pool an event with numbers for arguments.</summary>
    /// <param name="pool">The pool.</param>
    /// <param name="objectId">The object the event is for.</param>
    /// <param name="opcode">The event.</param>
    /// <param name="values">The arguments.</param>
    /// <returns>What the pool made of it.</returns>
    private static DmabufEvent Send(WaylandDmabufPool pool, uint objectId, int opcode, params ReadOnlySpan<uint> values)
    {
        var writer = new WaylandMessageWriter();
        writer.Begin(objectId, opcode);
        foreach (var value in values)
        {
            writer.WriteUInt(value);
        }

        writer.End();
        _ = WaylandMessageReader.TryReadHeader(writer.Written, out var header);
        var reader = new WaylandMessageReader(header, writer.Written[WaylandHeader.Length..]);
        return pool.Handle(objectId, opcode, ref reader);
    }

    /// <summary>Tells whether the pool took the size of its first frame, each made here as 1 by 1.</summary>
    /// <param name="pool">The pool.</param>
    /// <returns><see langword="true"/> when it did.</returns>
    private bool HasTheFrameSize(WaylandDmabufPool pool) => pool.Size == (_waiting.Length > 0 ? new SurfaceSize(1, 1) : default);

    /// <summary>Gives the pool new frames.</summary>
    /// <param name="connection">The connection.</param>
    /// <param name="pool">The pool.</param>
    /// <param name="pick">Chooses how many.</param>
    private void Give(WaylandConnection connection, WaylandDmabufPool pool, int pick)
    {
        var frames = new DmabufFrame[pick % FrameChoices];
        for (var i = 0; i < frames.Length; i++)
        {
            frames[i] = new(WaylandNative.MemfdCreate("hyperpresentation-fuzz", 0), 1 + i, 1, Stride, 0);
        }

        var before = connection.NewId();
        pool.SetFrames(frames);

        // The pool takes four at most; the descriptors of the rest stay with the caller.
        var count = Math.Min(frames.Length, MostBuffers);
        for (var i = count; i < frames.Length; i++)
        {
            _ = WaylandNative.Close(frames[i].Descriptor);
        }

        Forget();
        _failed = false;
        _waiting = new uint[count];
        _made = new uint[count];
        _busy = new bool[count];
        for (var i = 0; i < count; i++)
        {
            _waiting[i] = before + 1 + (uint)i;
        }
    }

    /// <summary>Answers the parameters of one buffer, when any are waiting.</summary>
    /// <param name="pool">The pool.</param>
    /// <param name="act">What happens.</param>
    private void Answer(WaylandDmabufPool pool, PoolAct act)
    {
        if (_waiting.Length == 0)
        {
            return;
        }

        var index = act.Pick % _waiting.Length;
        if (_waiting[index] == 0)
        {
            return;
        }

        var buffer = _next++;
        _ = Send(pool, _waiting[index], act.Kind == PoolStep.Created ? 0 : 1, buffer);
        _waiting[index] = 0;
        if (act.Kind == PoolStep.Created)
        {
            _made[index] = buffer;
        }
        else
        {
            _failed = true;
        }
    }

    /// <summary>Has the compositor finish with a buffer.</summary>
    /// <param name="pool">The pool.</param>
    /// <param name="pick">Chooses the buffer.</param>
    private void Return(WaylandDmabufPool pool, int pick)
    {
        if (_made.Length == 0 || _made[pick % _made.Length] == 0)
        {
            return;
        }

        _ = Send(pool, _made[pick % _made.Length], 0);
        _busy[pick % _made.Length] = false;
    }

    /// <summary>Finds the first buffer that was made and is not in use.</summary>
    /// <returns>Its index, or -1.</returns>
    private int Free()
    {
        for (var i = 0; i < _made.Length; i++)
        {
            if (_made[i] != 0 && !_busy[i])
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Forgets every buffer, as a release does. That one could not be made stays until new frames come.</summary>
    private void Forget()
    {
        _waiting = [];
        _made = [];
        _busy = [];
    }
}
