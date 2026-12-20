// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using HyperPresentation.Shared;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Animation;

/// <summary>
/// A set of tracks that run together over the frames of the window their elements are in. Start, stop and read it on the window's
/// thread. Where the system asks for less motion, it goes straight to where it would end.
/// </summary>
/// <remarks>
/// All the elements must be in one window. When two running storyboards move the same property, the one started last wins. A
/// storyboard ends quietly, with no <see cref="Finished"/>, when its first element leaves the window.
/// </remarks>
[DebuggerDisplay("Storyboard: {Tracks.Length} tracks, running={IsRunning}")]
public sealed class Storyboard : IDisposable
{
    /// <summary>The tracks.</summary>
    private readonly AnimationTrack[] _tracks;

    /// <summary>The value each track started from in this run.</summary>
    private readonly double[] _starts;

    /// <summary>Tells of each run that reached its end.</summary>
    private readonly Signal<RxVoid> _finished = new();

    /// <summary>Set to 1 once disposed.</summary>
    private int _disposed;

    /// <summary>Initializes a new instance of the <see cref="Storyboard"/> class.</summary>
    /// <param name="tracks">The tracks, at least one.</param>
    /// <exception cref="ArgumentException">There are no tracks.</exception>
    public Storyboard(params ReadOnlySpan<AnimationTrack> tracks)
    {
        if (tracks.IsEmpty)
        {
            throw new ArgumentException("A storyboard needs at least one track.", nameof(tracks));
        }

        _tracks = tracks.ToArray();
        _starts = new double[tracks.Length];
        Length = StoryboardRuns.LengthOf(tracks);
    }

    /// <summary>Gets the tracks.</summary>
    public ReadOnlySpan<AnimationTrack> Tracks => _tracks;

    /// <summary>Gets how many times it runs, or 0 to run until it is stopped.</summary>
    [Range(0, int.MaxValue)]
    public int Repeats { get; init; } = 1;

    /// <summary>Gets a value indicating whether each run goes back to where it started, taking as long again.</summary>
    public bool AutoReverse { get; init; }

    /// <summary>Gets a value indicating whether it has been started and has not ended.</summary>
    public bool IsRunning => Run.IsRunning;

    /// <summary>Gets the runs that reached their end.</summary>
    public IObservable<RxVoid> Finished => _finished;

    /// <summary>Gets the time one way through takes, in seconds.</summary>
    internal double Length { get; }

    /// <summary>Gets the values the tracks started from in this run.</summary>
    internal ReadOnlySpan<double> Starts => _starts;

    /// <summary>Gets or sets where the run is.</summary>
    internal StoryboardRun Run { get; set; }

    /// <summary>
    /// Starts from the beginning. Elements not in a window yet start once they are, which suits a layout that moves as it is first shown.
    /// </summary>
    public void Start()
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        for (var i = 0; i < _tracks.Length; i++)
        {
            var track = _tracks[i];
            _starts[i] = double.IsNaN(track.From) ? track.Property.Read(track.Element) : track.From;
        }

        StoryboardRuns.Begin(this);
    }

    /// <summary>Stops where it is. Each property keeps the value it has reached.</summary>
    public void Stop() => Run = default;

    /// <inheritdoc/>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        Run = default;
        _finished.CompleteAndDispose();
    }

    /// <summary>Tells that a run reached its end, unless it was stopped on the way.</summary>
    internal void Finish()
    {
        if (!IsRunning)
        {
            return;
        }

        Run = default;
        _finished.OnNext(RxVoid.Default);
    }
}
