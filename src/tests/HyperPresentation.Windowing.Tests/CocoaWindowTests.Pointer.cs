// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using CsCheck;
using HyperPresentation.Core.Input;
using HyperPresentation.Platform.MacOS.Cocoa;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Windowing.Tests;

/// <summary>What a Cocoa pointer event changes. The rule asks nothing of AppKit, so these run on every operating system.</summary>
[SupportedOSPlatform("macos")]
public sealed partial class CocoaWindowTests
{
    /// <summary>The highest event type generated, past every pointer type AppKit defines.</summary>
    private const int LastEventType = 30;

    /// <summary>The highest button number generated, past the back and forward buttons.</summary>
    private const int LastButton = 5;

    /// <summary>AppKit's <c>NSEventTypeOtherMouseDown</c>.</summary>
    private const int OtherMouseDown = 25;

    /// <summary>AppKit's <c>NSEventTypeOtherMouseUp</c>.</summary>
    private const int OtherMouseUp = 26;

    /// <summary>The button number AppKit gives the middle button.</summary>
    private const int MiddleButtonNumber = 2;

    /// <summary>
    /// What each event type that needs no button number changes, from AppKit's documented <c>NSEventType</c> values:
    /// LeftMouseDown 1, LeftMouseUp 2, RightMouseDown 3, RightMouseUp 4, MouseMoved 5, LeftMouseDragged 6,
    /// RightMouseDragged 7 and OtherMouseDragged 27.
    /// </summary>
    private static readonly Dictionary<int, CocoaPointerChange> DocumentedChanges = new()
    {
        [1] = new(WindowEventKind.PointerDown, PointerButtons.Left),
        [2] = new(WindowEventKind.PointerUp, PointerButtons.Left),
        [3] = new(WindowEventKind.PointerDown, PointerButtons.Right),
        [4] = new(WindowEventKind.PointerUp, PointerButtons.Right),
        [5] = new(WindowEventKind.PointerMoved, PointerButtons.None),
        [6] = new(WindowEventKind.PointerMoved, PointerButtons.None),
        [7] = new(WindowEventKind.PointerMoved, PointerButtons.None),
        [27] = new(WindowEventKind.PointerMoved, PointerButtons.None),
    };

    /// <summary>
    /// Verifies every event type and button number against the types AppKit documents: the left and right buttons by their own
    /// types, the middle button among the other-button types, the four move and drag types, and nothing else. The button number is
    /// read only for an other-button press or release.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PointerChangeOf_MatchesTheDocumentedEventTypes()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, LastEventType], Gen.Int[0, LastButton]).Sample(
            (type, button) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var reads = 0;
                var change = CocoaWindow.PointerChangeOf(
                    (nuint)type,
                    0,
                    _ =>
                    {
                        reads++;
                        return button;
                    });
                var otherButton = type is OtherMouseDown or OtherMouseUp;
                return change == Expected(type, button) && reads == (otherButton ? 1 : 0);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>
    /// Verifies that leaving the window's own tracking area reports the pointer leaving, with no position or buttons, and that leaving
    /// any other area reports nothing. Half the cases use the window's own area.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Exited_OnlyTheWindowsOwnAreaMeansThePointerLeft()
    {
        var checkedCases = 0;
        Gen.Select(Gen.ULong, Gen.ULong, Gen.Bool).Sample(
            (windowArea, other, own) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var area = own ? windowArea : other;
                var expected = area == windowArea ? new WindowEvent(WindowEventKind.PointerLeft, 0, 0, 0, 0) : default;
                return CocoaWindow.Exited(area, windowArea) == expected;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Gets what an event type and button should change.</summary>
    /// <param name="type">The event type.</param>
    /// <param name="button">The button number, counted from 0 for the left.</param>
    /// <returns>The change.</returns>
    private static CocoaPointerChange Expected(int type, int button)
    {
        if (button == MiddleButtonNumber && type is OtherMouseDown or OtherMouseUp)
        {
            return new(type == OtherMouseDown ? WindowEventKind.PointerDown : WindowEventKind.PointerUp, PointerButtons.Middle);
        }

        return DocumentedChanges.GetValueOrDefault(type);
    }
}
