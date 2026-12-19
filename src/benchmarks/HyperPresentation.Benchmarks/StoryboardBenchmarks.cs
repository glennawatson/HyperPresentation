// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using BenchmarkDotNet.Attributes;
using HyperPresentation.Controls.Animation;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Benchmarks;

/// <summary>
/// Measures a window with a storyboard running on the CPU backend, beside the same window at rest: a frame that only fades a notice,
/// and one that also slides it, which lays the window out again.
/// </summary>
public class StoryboardBenchmarks
{
    /// <summary>The rows of words in the window.</summary>
    private const int Rows = 12;

    /// <summary>The time between two frames, in seconds.</summary>
    private const double FrameTime = 1.0 / 60;

    /// <summary>How far the notice slides.</summary>
    private const double Slide = 40;

    /// <summary>The window at rest.</summary>
    private ControlWindow _still = null!;

    /// <summary>The window whose notice fades.</summary>
    private ControlWindow _fading = null!;

    /// <summary>The window whose notice slides and fades.</summary>
    private ControlWindow _sliding = null!;

    /// <summary>The storyboard that fades.</summary>
    private Storyboard _fade = null!;

    /// <summary>The storyboard that slides and fades.</summary>
    private Storyboard _arrive = null!;

    /// <summary>Creates the windows, starts the storyboards and draws each twice so every shape is cached.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _still = ControlWindows.Open(Form(new()));
        var faded = new InfoBar();
        _fading = ControlWindows.Open(Form(faded));
        _fade = new(new AnimationTrack(faded, AnimatedProperties.Opacity, 0)) { Repeats = 0, AutoReverse = true };
        _fade.Start();
        var moved = new InfoBar();
        _sliding = ControlWindows.Open(Form(moved));
        _arrive = new(new AnimationTrack(moved, AnimatedProperties.OffsetY, Slide), new AnimationTrack(moved, AnimatedProperties.Opacity, 0)) { Repeats = 0, AutoReverse = true };
        _arrive.Start();
        for (var i = 0; i <= 1; i++)
        {
            FrameAtRest();
            FrameFading();
            FrameSliding();
        }
    }

    /// <summary>Releases the windows.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        _fade.Dispose();
        _arrive.Dispose();
        ControlWindows.Close(_still);
        ControlWindows.Close(_fading);
        ControlWindows.Close(_sliding);
    }

    /// <summary>Draws the window with nothing moving.</summary>
    [Benchmark(Baseline = true)]
    public void FrameAtRest() => ControlWindows.Draw(_still);

    /// <summary>Draws the window while its notice fades.</summary>
    [Benchmark]
    public void FrameFading()
    {
        _fading.Host.Clock += FrameTime;
        ControlWindows.Draw(_fading);
    }

    /// <summary>Draws the window while its notice slides and fades.</summary>
    [Benchmark]
    public void FrameSliding()
    {
        _sliding.Host.Clock += FrameTime;
        ControlWindows.Draw(_sliding);
    }

    /// <summary>Builds a window with a notice over rows of words.</summary>
    /// <param name="notice">The notice.</param>
    /// <returns>The window's tree.</returns>
    private static Column Form(InfoBar notice)
    {
        notice.Title = "Saved";
        notice.Message = "Your notes are kept in Documents.";
        var column = new Column();
        column.Add(notice);
        for (var i = 0; i < Rows; i++)
        {
            column.Add(new Label { Text = "Words in a row of the window" });
        }

        return column;
    }
}
