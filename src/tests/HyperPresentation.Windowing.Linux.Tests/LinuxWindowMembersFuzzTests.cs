// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Input;
using HyperPresentation.Platform.Linux.Wayland;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Fuzz tests of members of the Wayland window pieces that are otherwise only reached through interfaces.</summary>
public sealed class LinuxWindowMembersFuzzTests
{
    /// <summary>The bits Shift, Control, Alt and Meta hold in a standard key map.</summary>
    private const uint ShiftBit = 1;

    /// <summary>The Control bit.</summary>
    private const uint ControlBit = 1 << 2;

    /// <summary>The Alt bit.</summary>
    private const uint AltBit = 1 << 3;

    /// <summary>The Meta bit.</summary>
    private const uint MetaBit = 1 << 6;

    /// <summary>Verifies the held modifiers are the depressed and latched ones, and never the locked.</summary>
    [Test]
    public void Keyboard_HoldsDepressedAndLatchedModifiers() =>
        Gen.Select(Gen.UInt, Gen.UInt, Gen.UInt, Gen.UInt, static (depressed, latched, locked, group) => new Mask(depressed, latched, locked, group))
            .Sample(
                static mask =>
                {
                    var keyboard = new WaylandKeyboard();
                    keyboard.SetModifiers(mask.Depressed, mask.Latched, mask.Locked, mask.Group);
                    var held = mask.Depressed | mask.Latched;
                    var expected = Bit(held, ShiftBit, KeyModifiers.Shift) | Bit(held, ControlBit, KeyModifiers.Control)
                        | Bit(held, AltBit, KeyModifiers.Alt) | Bit(held, MetaBit, KeyModifiers.Meta);
                    return keyboard.Modifiers == (uint)expected;
                },
                iter: FuzzCounts.Iterations);

    /// <summary>
    /// Verifies a live window has a real size and scale, attaches no accessibility tree until given one, and takes clipboard and drag
    /// calls made on it directly.
    /// </summary>
    [Test]
    public void AWaylandWindow_AnswersItsOwnMembers()
    {
        using var harness = WaylandWindowHarness.Start();
        var window = harness.Window;
        var compositions = new List<string>();
        using var watching = window.Compositions.SubscribeSafe(composition => compositions.Add(composition.Text));

        // Compositions reach the window only when an input method sends them, so none are seen.
        Gen.Select(Gen.Int[1, 1 + 1 + 1], Gen.String[0, 1 + 1 + 1], static (side, text) => new Picture(side, text))
            .Sample(
                picture =>
                {
                    var image = new ClipboardImage(picture.Side, picture.Side, new byte[picture.Side * picture.Side * sizeof(uint)]);
                    var path = $"/tmp/{Uri.EscapeDataString(picture.Name)}x";
                    var setImage = window.SetClipboardImage(image, CancellationToken.None);
                    var gotImage = window.GetClipboardImage(CancellationToken.None);
                    var setFiles = window.SetClipboardFiles([path]);
                    var gotFiles = window.GetClipboardFiles();
                    var dragged = window.StartFileDrag([path]);
                    return window.Scale > 0 && ReferenceEquals(window.Accessibility, harness.Bridge) && setImage && setFiles && !dragged && compositions.Count == 0
                        && (gotImage is null || (gotImage.Width == picture.Side && gotImage.Height == picture.Side))
                        && (gotFiles is null || gotFiles[0] == path);
                },
                iter: FuzzCounts.CostlyIterations,
                threads: 1);
    }

    /// <summary>Gives a modifier when its bit is held.</summary>
    /// <param name="held">The held bits.</param>
    /// <param name="bit">The bit.</param>
    /// <param name="modifier">The modifier.</param>
    /// <returns>The modifier, or none.</returns>
    private static KeyModifiers Bit(uint held, uint bit, KeyModifiers modifier) => (held & bit) != 0 ? modifier : default;

    /// <summary>A modifier event.</summary>
    /// <param name="Depressed">The keys held down.</param>
    /// <param name="Latched">The latched keys.</param>
    /// <param name="Locked">The locked keys.</param>
    /// <param name="Group">The layout.</param>
    private sealed record Mask(uint Depressed, uint Latched, uint Locked, uint Group);

    /// <summary>What is put on the clipboard.</summary>
    /// <param name="Side">A side of the picture.</param>
    /// <param name="Name">Part of a file name.</param>
    private sealed record Picture(int Side, string Name);
}
