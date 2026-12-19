// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Animation;

/// <summary>Moves running storyboards on by a frame. A frame allocates nothing.</summary>
internal static class StoryboardRuns
{
    /// <summary>The power the eased speeds follow.</summary>
    private const double Power = 3;

    /// <summary>The middle of an eased run.</summary>
    private const double Half = 0.5;

    /// <summary>The ways through a run that goes back.</summary>
    private const int ThereAndBack = 2;

    /// <summary>Gets the time one way through some tracks takes.</summary>
    /// <param name="tracks">The tracks.</param>
    /// <returns>The time, in seconds.</returns>
    internal static double LengthOf(ReadOnlySpan<AnimationTrack> tracks)
    {
        var longest = 0.0;
        foreach (var track in tracks)
        {
            longest = Math.Max(longest, (track.Delay + track.Duration).TotalSeconds);
        }

        return longest;
    }

    /// <summary>Gives a storyboard to the window its elements are in, or to the top of their tree until it is in one.</summary>
    /// <param name="board">The storyboard.</param>
    internal static void Begin(Storyboard board)
    {
        var wasRunning = board.IsRunning;
        board.Run = new(true, double.NaN);
        var first = board.Tracks[0].Element;
        var host = ElementChanges.Owner(first);
        if (wasRunning && host is null)
        {
            return;
        }

        var boards = host?.Storyboards ?? (TopOf(first).ElementState.Started ??= new([])).Boards;
        _ = boards.Remove(board);
        boards.Add(board);
        host?.Invalidate(false);
    }

    /// <summary>Hands on the storyboards started in a tree that has just joined another tree or a window.</summary>
    /// <param name="top">The element that was the top of the tree.</param>
    internal static void Joined(IElement top)
    {
        if (top.ElementState.Started is not { } waiting)
        {
            return;
        }

        top.ElementState.Started = null;
        foreach (var board in waiting.Boards)
        {
            if (!board.IsRunning)
            {
                continue;
            }

            board.Run = default;
            Begin(board);
        }
    }

    /// <summary>Moves a window's running storyboards on to its clock, before the frame is laid out.</summary>
    /// <param name="host">The window's tree.</param>
    /// <returns><see langword="true"/> while one still has further to go, so another frame is needed.</returns>
    internal static bool Advance(ElementHost host)
    {
        var boards = host.Storyboards;

        // A run that ends tells the app, which can start another; that one joins the end of the list and is moved in this frame too.
        var i = 0;
        while (i < boards.Count)
        {
            var board = boards[i];
            if (ElementChanges.Owner(board.Tracks[0].Element) != host)
            {
                board.Stop();
            }

            if (board.IsRunning && Move(board, host.Clock, host.Look.ReduceMotion))
            {
                i++;
                continue;
            }

            _ = boards.Remove(board);
            board.Finish();
        }

        return boards.Count > 0;
    }

    /// <summary>Gets how far along an eased value is.</summary>
    /// <param name="easing">The easing.</param>
    /// <param name="share">How much of the time has gone, from 0 to 1.</param>
    /// <returns>The share of the way, from 0 to 1.</returns>
    internal static double Ease(Easing easing, double share) => easing switch
    {
        Easing.In => Math.Pow(share, Power),
        Easing.InOut when share < Half => Math.Pow(share / Half, Power) * Half,
        Easing.InOut => 1 - (Math.Pow((1 - share) / Half, Power) * Half),
        Easing.Linear => share,
        _ => 1 - Math.Pow(1 - share, Power),
    };

    /// <summary>Moves one storyboard on.</summary>
    /// <param name="board">The storyboard.</param>
    /// <param name="clock">The frame's time, in seconds.</param>
    /// <param name="still">Whether to go straight to the end.</param>
    /// <returns><see langword="true"/> while it has further to go.</returns>
    private static bool Move(Storyboard board, double clock, bool still)
    {
        if (double.IsNaN(board.Run.Began))
        {
            board.Run = new(true, clock);
        }

        var length = board.Length;
        var pass = board.AutoReverse ? length * ThereAndBack : length;
        var gone = clock - board.Run.Began;
        if (still || pass <= 0 || (board.Repeats > 0 && gone >= pass * board.Repeats))
        {
            Place(board, board.AutoReverse ? 0 : length);
            return false;
        }

        var at = gone % pass;
        Place(board, at > length ? pass - at : at);
        return true;
    }

    /// <summary>Sets each track's property to its value at a time.</summary>
    /// <param name="board">The storyboard.</param>
    /// <param name="time">The time from the start, in seconds.</param>
    private static void Place(Storyboard board, double time)
    {
        var tracks = board.Tracks;
        for (var i = 0; i < tracks.Length; i++)
        {
            var track = tracks[i];
            var since = time - track.Delay.TotalSeconds;
            var share = since >= track.Duration.TotalSeconds ? 1 : Math.Max(since, 0) / track.Duration.TotalSeconds;
            var from = board.Starts[i];

            // The last value is the one asked for, not one a rounding away from it.
            track.Property.Write(track.Element, share >= 1 ? track.To : from + ((track.To - from) * Ease(track.Easing, share)));
        }
    }

    /// <summary>Gets the top of an element's tree.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The top element.</returns>
    private static IElement TopOf(IElement element)
    {
        while (element.Parent is { } parent)
        {
            element = parent;
        }

        return element;
    }
}
