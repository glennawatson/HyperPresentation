// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks that a tree of elements draws the same way each time, in any size, and the state each element is drawn in.</summary>
public sealed class ElementPainterFuzzTests
{
    /// <summary>The largest side of the window.</summary>
    private const int MostSide = 160;

    /// <summary>The most elements in a tree.</summary>
    private const int MostElements = 10;

    /// <summary>The gap between the pixels that are compared.</summary>
    private const int PixelGap = 3;

    /// <summary>The kinds of element in a tree.</summary>
    private enum PainterKind
    {
        /// <summary>A button.</summary>
        Button = 0,

        /// <summary>A label.</summary>
        Label = 1,

        /// <summary>A check box.</summary>
        CheckBox = 2,

        /// <summary>A switch.</summary>
        Switch = 3,

        /// <summary>A text field.</summary>
        TextField = 4,

        /// <summary>A slider.</summary>
        Slider = 5,

        /// <summary>A progress bar.</summary>
        ProgressBar = 6,

        /// <summary>A group of one button.</summary>
        Group = 7,

        /// <summary>A card of one label.</summary>
        Card = 8,

        /// <summary>A scroll view of two buttons.</summary>
        ScrollView = 9,

        /// <summary>A list.</summary>
        ListView = 10,

        /// <summary>A table.</summary>
        Table = 11,
    }

    /// <summary>Gets how an element of the tree is: its kind, whether it shows and whether it is on.</summary>
    private static Gen<PainterSpec> Specs { get; } = Gen.Select(
        Gen.Enum<PainterKind>(),
        Gen.Frequency((FuzzCounts.Common, Gen.Const(true)), (FuzzCounts.Rare, Gen.Const(false))),
        Gen.Frequency((FuzzCounts.Common, Gen.Const(true)), (FuzzCounts.Rare, Gen.Const(false))),
        FuzzValues.Text,
        static (kind, shown, enabled, text) => new PainterSpec(kind, shown, enabled, text ?? string.Empty));

    /// <summary>Verifies a tree draws without failing in any size, and leaves the clip as it found it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Paint_AnyTreeAndSize_LeavesTheClipAsItWas()
    {
        var checkedCases = 0;
        Gen.Select(Specs.Array[0, MostElements], Gen.Int[1, MostSide], Gen.Int[1, MostSide]).Sample(
            (specs, width, height) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var column = new Column();
                foreach (var spec in specs)
                {
                    column.Add(Make(spec));
                }

                using var driver = new ElementDriver(column, width, height);
                driver.Paint();
                var clip = driver.Host.Clip;
                driver.Paint();
                return driver.Host.Clip == clip;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies a tree of elements that are all hidden draws nothing but the backdrop.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Paint_AnyTreeOfHiddenElements_DrawsOnlyTheBackdrop()
    {
        var checkedCases = 0;
        Gen.Select(Specs.Array[0, MostElements], Gen.Int[1, MostSide], Gen.Int[1, MostSide]).Sample(
            (specs, width, height) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var column = new Column();
                foreach (var spec in specs)
                {
                    column.Add(Make(spec with { Shown = false }));
                }

                using var driver = new ElementDriver(column, width, height);
                driver.Paint();
                var pixels = Pixels(driver, width, height);
                return Array.TrueForAll(pixels, pixel => pixel == pixels[0]);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies an element that cannot be used is drawn disabled, and otherwise hover, press and focus show exactly as the host holds them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task StateOf_AnyHostState_ShowsWhatTheHostHolds()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Bool, Gen.Bool, Gen.Bool, Gen.Bool, Gen.Bool, Gen.Bool, Gen.Bool).Sample(
            (enabled, hovered, pressed, focused, visible, field, shown) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                IElement element = field ? new TextField { IsEnabled = enabled } : new Button { Text = "Go", IsEnabled = enabled };
                using var driver = new ElementDriver(element, MostSide, MostSide);
                var host = driver.Host;
                host.Hovered = hovered ? element : null;
                host.Pressed = pressed ? element : null;
                host.Focused = focused ? element : null;
                host.FocusVisible = visible;
                var state = ElementPainter.StateOf(host, element);
                if (!enabled)
                {
                    return state == ControlState.Disabled;
                }

                var expected = ControlState.None;
                expected |= hovered ? ControlState.Hovered : ControlState.None;
                expected |= hovered && pressed ? ControlState.Pressed : ControlState.None;
                expected |= focused && (visible || field) ? ControlState.Focused : ControlState.None;
                return state == expected && (shown || state is not ControlState.Disabled);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Makes the element a spec describes.</summary>
    /// <param name="spec">The spec.</param>
    /// <returns>The element.</returns>
    private static IElement Make(PainterSpec spec)
    {
        IElement element = spec.Kind switch
        {
            PainterKind.Button => new Button { Text = spec.Text },
            PainterKind.Label => new Label { Text = spec.Text },
            PainterKind.CheckBox => new CheckBox { Text = spec.Text, IsChecked = spec.Text.Length > 0 },
            PainterKind.Switch => new Switch { Text = spec.Text, IsOn = spec.Text.Length > 1 },
            PainterKind.TextField => new TextField { Text = spec.Text, Placeholder = spec.Text },
            PainterKind.Slider => new Slider { Value = spec.Text.Length },
            PainterKind.ProgressBar => new ProgressBar { Value = spec.Text.Length },
            PainterKind.Group => Holding(new Group { Title = spec.Text }, new Button { Text = spec.Text }),
            PainterKind.Card => Holding(new Card(), new Label { Text = spec.Text }),
            PainterKind.ScrollView => Holding(new ScrollView(), new Button { Text = "One" }, new Button { Text = "Two" }),
            PainterKind.ListView => new ListView { Items = [spec.Text, spec.Text] },
            _ => new Table { Columns = [spec.Text], Rows = [[spec.Text]] },
        };
        element.IsVisible = spec.Shown;
        element.IsEnabled = spec.Enabled;
        return element;
    }

    /// <summary>Puts children in a panel.</summary>
    /// <param name="panel">The panel to fill.</param>
    /// <param name="children">The children to put in.</param>
    /// <returns>The panel that was filled.</returns>
    private static IPanel Holding(IPanel panel, params IElement[] children)
    {
        foreach (var child in children)
        {
            panel.Add(child);
        }

        return panel;
    }

    /// <summary>Reads every few pixels of the frame.</summary>
    /// <param name="driver">The driver of the window.</param>
    /// <param name="width">How many columns of pixels the frame has.</param>
    /// <param name="height">How many rows of pixels the frame has.</param>
    /// <returns>The pixels.</returns>
    private static uint[] Pixels(ElementDriver driver, int width, int height)
    {
        var pixels = new List<uint>();
        for (var y = 0; y < height; y += PixelGap)
        {
            for (var x = 0; x < width; x += PixelGap)
            {
                pixels.Add(driver.Frame.Pixel(x, y));
            }
        }

        return [.. pixels];
    }

    /// <summary>How an element of the tree is.</summary>
    /// <param name="Kind">Its kind.</param>
    /// <param name="Shown">Whether it shows.</param>
    /// <param name="Enabled">Whether it is on.</param>
    /// <param name="Text">The text it holds.</param>
    private sealed record PainterSpec(PainterKind Kind, bool Shown, bool Enabled, string Text);
}
