// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a colour editor makes the colours the user chooses solid unless it shows alpha, and signals only changes.</summary>
public sealed class ColorEditorMemberTests
{
    /// <summary>The most colours in one fuzz case.</summary>
    private const int MostColors = 12;

    /// <summary>The bits an opaque colour has set in its top byte.</summary>
    private const uint Solid = 0xFF000000;

    /// <summary>A half transparent teal.</summary>
    private const uint HalfTeal = 0x80008080;

    /// <summary>The same teal made solid.</summary>
    private const uint SolidTeal = 0xFF008080;

    /// <summary>The most an alpha can be.</summary>
    private const int MostAlpha = 255;

    /// <summary>Verifies that without alpha a colour the user chooses becomes solid, and the change is signalled.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_WithoutAlpha_MakesTheColourSolid()
    {
        using var editor = new ColorEditor();
        var seen = new List<uint>();
        using var watch = editor.ColorChanged.SubscribeSafe(seen.Add);

        editor.Choose(HalfTeal);

        using (Assert.Multiple())
        {
            await Assert.That(editor.Color).IsEqualTo(SolidTeal);
            await Assert.That(seen).IsEquivalentTo([SolidTeal]);
            await Assert.That(editor.Alpha).IsEqualTo(MostAlpha);
        }
    }

    /// <summary>Verifies that with alpha a colour keeps its alpha.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_WithAlpha_KeepsTheAlpha()
    {
        using var editor = new ColorEditor { ShowAlpha = true };

        editor.Choose(HalfTeal);

        await Assert.That(editor.Color).IsEqualTo(HalfTeal);
    }

    /// <summary>Verifies that choosing the colour it already has signals nothing, and a colour set from code signals nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_TheSameColour_AndSettingFromCode_SignalNothing()
    {
        using var editor = new ColorEditor { Color = SolidTeal };
        var signals = 0;
        using var watch = editor.ColorChanged.SubscribeSafe(_ => signals++);

        editor.Choose(SolidTeal);
        editor.Color = HalfTeal;

        await Assert.That(signals).IsEqualTo(0);
    }

    /// <summary>Verifies that a disabled editor ignores a choice.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_WhenDisabled_IsIgnored()
    {
        using var editor = new ColorEditor { Color = SolidTeal, IsEnabled = false };

        editor.Choose(Solid);

        await Assert.That(editor.Color).IsEqualTo(SolidTeal);
    }

    /// <summary>Verifies that after any run of choices, solid editors only hold solid colours, alpha editors hold the colour chosen, and each change is signalled.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyChoices_KeepTheColourSolidUnlessAlphaIsShown()
    {
        var cases = 0;
        Gen.Select(Gen.Bool, Gen.UInt.Array[0, MostColors]).Sample(
            (showAlpha, colors) =>
            {
                _ = Interlocked.Increment(ref cases);
                using var editor = new ColorEditor { ShowAlpha = showAlpha };
                var signals = 0;
                using var watch = editor.ColorChanged.SubscribeSafe(_ => signals++);
                var held = editor.Color;
                var expectedSignals = 0;
                foreach (var color in colors)
                {
                    var expected = showAlpha ? color : color | Solid;
                    editor.Choose(color);
                    expectedSignals += expected == held ? 0 : 1;
                    held = expected;
                    if (editor.Color != expected || (!showAlpha && editor.Alpha != MostAlpha))
                    {
                        return false;
                    }
                }

                return signals == expectedSignals;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that keys, drags and clicks on a solid editor keep its colour solid.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsASolidEditorSolid() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new ColorEditor { Color = SolidTeal },
            static editor => editor.Alpha == MostAlpha)).IsTrue();
}
