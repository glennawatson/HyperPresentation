// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks that an event's code and modifiers are read as the key, buttons and held modifiers they stand for.</summary>
public sealed class WindowEventTests
{
    /// <summary>The position of the events the tests make.</summary>
    private const int At = 5;

    /// <summary>The scroll units of one notch of a wheel.</summary>
    private const int NotchUnits = 120;

    /// <summary>Verifies that the code is read as a key or as buttons and the modifiers as the keys held, and a notch of scrolling is 120 units.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CodeAndModifiers_AreReadAsTheirTypes()
    {
        var press = new WindowEvent(WindowEventKind.KeyDown, At, At, (uint)Key.Enter, (uint)(KeyModifiers.Shift | KeyModifiers.Control));
        var click = new WindowEvent(WindowEventKind.PointerDown, At, At, (uint)PointerButtons.Right, 0);

        await Assert.That(press.Key).IsEqualTo(Key.Enter);
        await Assert.That(press.Held).IsEqualTo(KeyModifiers.Shift | KeyModifiers.Control);
        await Assert.That(click.Buttons).IsEqualTo(PointerButtons.Right);
        await Assert.That(WindowEvent.ScrollNotch).IsEqualTo(NotchUnits);
    }
}
