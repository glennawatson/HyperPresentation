// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using BenchmarkDotNet.Attributes;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Benchmarks;

/// <summary>
/// Measures the controls that pick a value on the CPU backend: a frame of radio buttons, segments, a rating, a range slider, a spinner,
/// a time picker, a pager and a step indicator, their layout, and the keyboard and pointer choosing a value.
/// </summary>
public class ChoiceControlsBenchmarks
{
    /// <summary>The most stars the rating shows.</summary>
    private const int Stars = 5;

    /// <summary>The stars the rating starts with.</summary>
    private const int StartStars = 3;

    /// <summary>The range slider's lowest value.</summary>
    private const double SliderMinimum = 0;

    /// <summary>The range slider's highest value.</summary>
    private const double SliderMaximum = 100;

    /// <summary>The range slider's lower handle.</summary>
    private const double SliderLower = 20;

    /// <summary>The range slider's upper handle.</summary>
    private const double SliderUpper = 80;

    /// <summary>The pages the pager counts.</summary>
    private const int Pages = 40;

    /// <summary>The page the pager starts on.</summary>
    private const int StartPage = 12;

    /// <summary>The hours of the time shown.</summary>
    private const int Hour = 14;

    /// <summary>The minutes of the time shown.</summary>
    private const int Minute = 30;

    /// <summary>The spinner's choices.</summary>
    private const int SpinnerChoices = 12;

    /// <summary>The window.</summary>
    private ControlWindow _window = null!;

    /// <summary>The segments the keyboard walks.</summary>
    private SegmentedControl _segments = null!;

    /// <summary>The range slider the keyboard walks.</summary>
    private RangeSlider _range = null!;

    /// <summary>The rating the pointer clicks.</summary>
    private Rating _rating = null!;

    /// <summary>The x of the middle of the rating.</summary>
    private int _ratingX;

    /// <summary>The y of the middle of the rating.</summary>
    private int _ratingY;

    /// <summary>Creates the backend and the window, and draws each frame twice so every shape is cached.</summary>
    /// <exception cref="InvalidOperationException">The form does not use a key or click the benchmarks send it.</exception>
    [GlobalSetup]
    public void Setup()
    {
        _segments = new SegmentedControl { Items = ["Day", "Week", "Month", "Year"] };
        _range = new RangeSlider { Minimum = SliderMinimum, Maximum = SliderMaximum, Lower = SliderLower, Upper = SliderUpper, ShowTicks = true };
        _rating = new Rating { Maximum = Stars, Value = StartStars };
        _window = ControlWindows.Open(Form());
        _ratingX = (int)(_rating.Bounds.X + (_rating.Bounds.Width / Stars));
        _ratingY = (int)(_rating.Bounds.Y + (_rating.Bounds.Height / (1 + 1)));
        _window.Host.Focus(_segments);

        if (!SegmentKeys() || !RangeKeys() || !RatingClick())
        {
            throw new InvalidOperationException("The form did not use the keys and clicks the benchmarks send it.");
        }

        Frame();
        Frame();
    }

    /// <summary>Releases the window, the shapes and the backend.</summary>
    [GlobalCleanup]
    public void Cleanup() => ControlWindows.Close(_window);

    /// <summary>Draws the whole window of choice controls, laid out already.</summary>
    [Benchmark]
    public void Frame() => ControlWindows.Draw(_window);

    /// <summary>Measures and places the window, as after a resize or a change of text size.</summary>
    [Benchmark]
    public void Layout() => ControlWindows.Arrange(_window);

    /// <summary>Moves the segments one on with Right and back with Left.</summary>
    /// <returns>Whether the segments used both keys.</returns>
    [Benchmark]
    public bool SegmentKeys()
    {
        _window.Host.Focus(_segments);
        var next = ElementInput.Handle(_window.Host, new(WindowEventKind.KeyDown, 0, 0, (uint)Key.Right, 0));
        var back = ElementInput.Handle(_window.Host, new(WindowEventKind.KeyDown, 0, 0, (uint)Key.Left, 0));
        return next && back;
    }

    /// <summary>Moves the range slider's handle up with Right and back with Left.</summary>
    /// <returns>Whether the slider used both keys.</returns>
    [Benchmark]
    public bool RangeKeys()
    {
        _window.Host.Focus(_range);
        var up = ElementInput.Handle(_window.Host, new(WindowEventKind.KeyDown, 0, 0, (uint)Key.Right, 0));
        var down = ElementInput.Handle(_window.Host, new(WindowEventKind.KeyDown, 0, 0, (uint)Key.Left, 0));
        return up && down;
    }

    /// <summary>Clicks the rating on its first star and then on its middle one.</summary>
    /// <returns>Whether the rating used both clicks.</returns>
    [Benchmark]
    public bool RatingClick()
    {
        var first = ControlWindows.Click(_window, _ratingX, _ratingY);
        var middle = ControlWindows.Click(_window, _ratingX * StartStars, _ratingY);
        return first && middle;
    }

    /// <summary>Builds the window of choice controls.</summary>
    /// <returns>The window's tree.</returns>
    private Column Form()
    {
        var radios = new RadioGroup { SelectedIndex = 1 };
        foreach (var text in (string[])["Single page", "Two pages", "Scrolling"])
        {
            radios.Add(new RadioButton { Text = text });
        }

        var column = new Column();
        column.Add(radios);
        column.Add(_segments);
        column.Add(_rating);
        column.Add(_range);
        column.Add(new ItemSpinner { Items = Enumerable.Range(1, SpinnerChoices).Select(static i => i.ToString(CultureInfo.InvariantCulture)).ToArray() });
        column.Add(new TimePicker(CultureInfo.InvariantCulture) { Time = new TimeOnly(Hour, Minute) });
        column.Add(new Pager { PageCount = Pages, Page = StartPage });
        column.Add(new StepIndicator { Steps = ["Open", "Read", "Mark", "Save"], Current = 1 });
        return column;
    }
}
