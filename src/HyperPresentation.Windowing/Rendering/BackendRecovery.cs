// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Windowing.Rendering;

/// <summary>
/// Makes a window's next render backend after its graphics device is lost, as after a driver update or reset. A window holds one
/// of these for its life and calls it from its own thread.
/// </summary>
[DebuggerDisplay("BackendRecovery: {_losses} recent losses")]
public sealed class BackendRecovery
{
    /// <summary>The most losses close together after which the window draws on the CPU, because the GPU does not stay up.</summary>
    private const int GpuLossLimit = 3;

    /// <summary>How long a window runs without a loss before earlier ones are forgotten.</summary>
    private static readonly TimeSpan Forgotten = TimeSpan.FromMinutes(1);

    /// <summary>The clock.</summary>
    private readonly TimeProvider _time;

    /// <summary>When the last loss was.</summary>
    private long _last;

    /// <summary>The losses since the last quiet spell.</summary>
    private int _losses;

    /// <summary>Initializes a new instance of the <see cref="BackendRecovery"/> class that reads the system clock.</summary>
    public BackendRecovery()
        : this(TimeProvider.System)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="BackendRecovery"/> class.</summary>
    /// <param name="time">The clock that tells losses close together from rare ones.</param>
    public BackendRecovery(TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(time);
        _time = time;
    }

    /// <summary>Gets the most losses close together before the window stays on the CPU.</summary>
    public static int MostGpuLosses => GpuLossLimit;

    /// <summary>
    /// Disposes a lost backend and makes the one that takes its place: a new GPU backend of the same kind, so that surfaces
    /// made by the lost one's factory still draw, or the CPU backend when there is none or the GPU keeps being lost.
    /// </summary>
    /// <typeparam name="TState">What the backends are made from.</typeparam>
    /// <param name="lost">The backend whose device was lost. It goes first, as a window takes one swapchain at a time.</param>
    /// <param name="state">What both factories are given.</param>
    /// <param name="gpu">Makes a GPU backend of the lost kind, or returns <see langword="null"/>.</param>
    /// <param name="cpu">Makes the CPU backend.</param>
    /// <returns>The new backend, which the caller sizes and owns.</returns>
    public IRenderBackend Replace<TState>(IRenderBackend lost, TState state, Func<TState, IRenderBackend?> gpu, Func<TState, IRenderBackend> cpu)
    {
        ArgumentNullException.ThrowIfNull(lost);
        ArgumentNullException.ThrowIfNull(gpu);
        ArgumentNullException.ThrowIfNull(cpu);

        var kind = lost.Kind;
        lost.Dispose();
        var preference = kind == RenderBackendKind.Cpu || KeepsBeingLost() ? RenderBackendPreference.Cpu : RenderBackendPreference.Gpu;
        return RenderBackendSelector.Choose(
            preference,
            new Attempt<TState>(state, kind, gpu, cpu),
            static attempt => OfKind(attempt.Gpu(attempt.State), attempt.Kind),
            static attempt => attempt.Cpu(attempt.State)).Backend;
    }

    /// <summary>Keeps a backend only when it is of the kind the lost one was.</summary>
    /// <param name="made">The backend, or <see langword="null"/>.</param>
    /// <param name="kind">The kind.</param>
    /// <returns>The backend, or <see langword="null"/> after disposing one of another kind.</returns>
    private static IRenderBackend? OfKind(IRenderBackend? made, RenderBackendKind kind)
    {
        if (made is null || made.Kind == kind)
        {
            return made;
        }

        made.Dispose();
        return null;
    }

    /// <summary>Counts a loss.</summary>
    /// <returns><see langword="true"/> when there have been too many close together.</returns>
    private bool KeepsBeingLost()
    {
        var now = _time.GetTimestamp();
        if (_losses > 0 && _time.GetElapsedTime(_last, now) >= Forgotten)
        {
            _losses = 0;
        }

        _last = now;
        _losses++;
        return _losses > GpuLossLimit;
    }

    /// <summary>What one replacement is made from.</summary>
    /// <typeparam name="TState">What the backends are made from.</typeparam>
    /// <param name="State">The window the factories work on.</param>
    /// <param name="Kind">The kind of the lost backend.</param>
    /// <param name="Gpu">Makes a GPU backend for this attempt.</param>
    /// <param name="Cpu">Makes the fallback.</param>
    private sealed record Attempt<TState>(TState State, RenderBackendKind Kind, Func<TState, IRenderBackend?> Gpu, Func<TState, IRenderBackend> Cpu);
}
