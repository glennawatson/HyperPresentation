// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using BenchmarkDotNet.Attributes;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Benchmarks;

/// <summary>
/// Measures the controls that show a state or a person on the CPU backend: a frame of avatars, a busy indicator, info bars, skeletons,
/// separators, checkable tags and a shortcut field, their layout, and the pointer toggling a tag.
/// </summary>
public class StatusControlsBenchmarks
{
    /// <summary>The lines of text the skeleton stands in for.</summary>
    private const int SkeletonLines = 4;

    /// <summary>The window.</summary>
    private ControlWindow _window = null!;

    /// <summary>The tag the pointer toggles.</summary>
    private Tag _tag = null!;

    /// <summary>The x of the middle of the tag.</summary>
    private int _tagX;

    /// <summary>The y of the middle of the tag.</summary>
    private int _tagY;

    /// <summary>Creates the backend and the window, and draws each frame twice so every shape is cached.</summary>
    /// <exception cref="InvalidOperationException">The tag does not use the click the benchmark sends it.</exception>
    [GlobalSetup]
    public void Setup()
    {
        _tag = new Tag { Text = "Reading", IsCheckable = true };
        _window = ControlWindows.Open(Form());
        _tagX = (int)(_tag.Bounds.X + (_tag.Bounds.Width / (1 + 1)));
        _tagY = (int)(_tag.Bounds.Y + (_tag.Bounds.Height / (1 + 1)));

        if (!TagClick())
        {
            throw new InvalidOperationException("The tag did not use the click the benchmark sends it.");
        }

        Frame();
        Frame();
    }

    /// <summary>Releases the window, the shapes and the backend.</summary>
    [GlobalCleanup]
    public void Cleanup() => ControlWindows.Close(_window);

    /// <summary>Draws the whole window of status controls, laid out already.</summary>
    [Benchmark]
    public void Frame() => ControlWindows.Draw(_window);

    /// <summary>Measures and places the window, as after a resize or a change of text size.</summary>
    [Benchmark]
    public void Layout() => ControlWindows.Arrange(_window);

    /// <summary>Clicks the checkable tag, which checks it.</summary>
    /// <returns>Whether the tag used the click.</returns>
    [Benchmark]
    public bool TagClick() => ControlWindows.Click(_window, _tagX, _tagY);

    /// <summary>Builds the window of status controls.</summary>
    /// <returns>The window's tree.</returns>
    private Column Form()
    {
        var people = new Row();
        foreach (var name in (string[])["Ada Lovelace", "Grace Hopper", "Alan Turing"])
        {
            people.Add(new Avatar { Text = name });
        }

        people.Add(new BusyIndicator { IsActive = true, Text = "Opening" });

        var skeletons = new Row();
        skeletons.Add(new Skeleton { Shape = SkeletonShape.Circle });
        skeletons.Add(new Skeleton { Shape = SkeletonShape.Block });
        skeletons.Add(new Skeleton { Shape = SkeletonShape.Text, Lines = SkeletonLines });

        var tags = new Row();
        tags.Add(_tag);
        tags.Add(new Tag { Text = "Notes", IsRemovable = true });

        var column = new Column();
        column.Add(people);
        column.Add(new InfoBar { Kind = InfoKind.Information, Title = "Saved", Message = "Your notes are kept in Documents.", IsClosable = true });
        column.Add(new InfoBar { Kind = InfoKind.Error, Title = "Cannot print", Message = "The printer is not answering." });
        column.Add(new Separator());
        column.Add(skeletons);
        column.Add(tags);
        column.Add(new ShortcutField { Placeholder = "Press a shortcut" });
        return column;
    }
}
