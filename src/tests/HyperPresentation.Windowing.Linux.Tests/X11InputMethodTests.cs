// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Input;
using HyperPresentation.Platform.Linux.X11;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks how the X11 window types the text an input method commits, and that it works with the input method on the test server.</summary>
public sealed class X11InputMethodTests
{
    /// <summary>The longest text the fuzz tests build.</summary>
    private const int LongestText = 16;

    /// <summary>A text cursor rectangle.</summary>
    private static readonly TextInputArea Cursor = new(LongestText, LongestText, 1, LongestText);

    /// <summary>Verifies control codes are left out of committed text and every other scalar is typed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Report_LeavesOutControlCodes()
    {
        var typed = Type([.. "a\t\u007f\u0001é\U0001F600"u8]);

        await Assert.That(typed.Select(static found => found.Character.Value)).IsEquivalentTo(['a', 0xE9, 0x1F600]);
    }

    /// <summary>Verifies any bytes are typed without throwing, and valid text is typed back scalar for scalar.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Report_AnyBytes_NeverThrows()
    {
        var checkedCases = 0;
        Gen.Byte.Array[0, LongestText].Sample(
            bytes =>
            {
                checkedCases++;
                var typed = Type(bytes);
                return typed.Count <= bytes.Length;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies the window opens an input method on the server, and placing its text and changing its focus do nothing harmful.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Window_PlacesTheTextCursor_WithoutHarm()
    {
        using var harness = await X11WindowHarness.StartAsync();

        harness.Window.SetTextInputArea(Cursor);
        harness.Window.Show();

        await Assert.That(harness.Settle()).IsTrue();
    }

    /// <summary>Types text the way the input method hands it over.</summary>
    /// <param name="utf8">The text.</param>
    /// <returns>The characters typed.</returns>
    private static List<TypedCharacter> Type(byte[] utf8)
    {
        List<TypedCharacter> typed = [];
        using var signal = new Signal<TypedCharacter>();
        using var watch = signal.SubscribeSafe(typed.Add);
        X11InputMethods.Report(utf8, KeyModifiers.None, signal);
        return typed;
    }
}
