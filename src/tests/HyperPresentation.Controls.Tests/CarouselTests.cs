// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks a carousel shows one child at a time and moves by its arrows, dots and keys.</summary>
public sealed class CarouselTests
{
    /// <summary>The frame's width.</summary>
    private const int Width = 640;

    /// <summary>The frame's height.</summary>
    private const int Height = 480;

    /// <summary>The number of children of most tests.</summary>
    private const int Three = 3;

    /// <summary>More children than dots are drawn for.</summary>
    private const int Many = 25;

    /// <summary>The most operations one property case runs.</summary>
    private const int MostSteps = 24;

    /// <summary>Checks the arrows and dots move the carousel, a click between dots does nothing, and only the child shown is reached.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Strip_MovesTheCarousel()
    {
        using var carousel = Children(Three);
        using var driver = new ElementDriver(carousel, Width, Height);
        var moves = new List<int>();
        using var watch = carousel.SelectedIndexChanged.SubscribeSafe(moves.Add);
        driver.Layout();
        var look = driver.Host.Look;
        var strip = ElementCarousels.StripOf(look, carousel);
        var middleY = strip.Y + (strip.Height / (1 + 1));

        driver.ClickAt(strip.Right - 1, middleY);
        driver.ClickAt(strip.X + 1, middleY);
        driver.ClickAt(DotX(look, strip, Three, Three - 1), middleY);
        driver.ClickAt(strip.X + (look.Metrics.ControlHeight * (1 + 1)), middleY);
        var shown = carousel.SelectedItem;
        var hit = ElementInput.HitTest(driver.Host, ElementDriver.MiddleX(carousel.Children[0]), ElementDriver.MiddleY(carousel.Children[0]));
        _ = ElementCarousels.Click(look, carousel, strip.X, strip.Y - 1);
        carousel.SelectedIndex = 0;
        driver.Layout();
        var first = ElementInput.HitTest(driver.Host, ElementDriver.MiddleX(carousel.Children[0]), ElementDriver.MiddleY(carousel.Children[0]));

        await Assert.That(moves).IsEquivalentTo([1, 0, Three - 1]);
        await Assert.That(shown).IsSameReferenceAs(carousel.Children[Three - 1]);
        await Assert.That(hit).IsSameReferenceAs(carousel.Children[Three - 1]);
        await Assert.That(first).IsSameReferenceAs(carousel.Children[0]);
    }

    /// <summary>Checks the keys move one child and to the ends, a looping carousel wraps round, and the strip lights under the pointer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Keys_AndLooping_MoveThroughTheChildren()
    {
        using var carousel = Children(Three);
        using var driver = new ElementDriver(carousel, Width, Height);
        driver.Host.Focus(carousel);

        _ = driver.Key(Key.Left);
        var stuck = carousel.SelectedIndex;
        _ = driver.Key(Key.End);
        var end = carousel.SelectedIndex;
        _ = driver.Key(Key.Home);
        var home = carousel.SelectedIndex;
        carousel.IsLooping = true;
        _ = driver.Key(Key.Left);
        var wrapped = carousel.SelectedIndex;
        _ = driver.Key(Key.Right);
        var unused = ElementKinds.Key(driver.Host, carousel, Key.A, KeyModifiers.None);
        var strip = ElementCarousels.StripOf(driver.Host.Look, carousel);
        var lit = driver.Move(strip.X + 1, strip.Y + 1);
        var litPart = carousel.HoverPart;
        driver.Paint();
        carousel.IsLooping = false;
        carousel.SelectedIndex = 0;
        driver.Paint();
        var same = driver.Move(strip.X + 1 + 1, strip.Y + 1);
        _ = driver.Move(strip.X + (strip.Width / (1 + 1)) + 1, strip.Y + (strip.Height / (1 + 1)));
        var dot = carousel.HoverPart;
        driver.Paint();
        _ = ElementCarousels.Hover(driver.Host.Look, carousel, ElementDriver.MiddleX(carousel), carousel.Bounds.Y + 1);
        var offStrip = carousel.HoverPart;
        _ = driver.Leave();

        await Assert.That(stuck).IsEqualTo(0);
        await Assert.That(end).IsEqualTo(Three - 1);
        await Assert.That(home).IsEqualTo(0);
        await Assert.That(wrapped).IsEqualTo(Three - 1);
        await Assert.That(carousel.SelectedIndex).IsEqualTo(0);
        await Assert.That(unused).IsFalse();
        await Assert.That(lit).IsTrue();
        await Assert.That(litPart).IsEqualTo(CarouselPainter.Previous);
        await Assert.That(same).IsFalse();
        await Assert.That(dot).IsGreaterThanOrEqualTo(0);
        await Assert.That(offStrip).IsEqualTo(CarouselPainter.None);
        await Assert.That(carousel.HoverPart).IsEqualTo(CarouselPainter.None);
    }

    /// <summary>Checks what a reader hears, and that an empty or disabled carousel does not move.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Reader_AndLimits()
    {
        using var carousel = Children(Three);
        using var empty = new Carousel { SelectedIndex = Three };
        using var off = Children(Three);
        off.IsEnabled = false;

        empty.Next();
        off.Next();
        carousel.SelectedIndex = Many;

        await Assert.That(ElementKinds.Role(carousel)).IsEqualTo(AccessibleRole.Group);
        await Assert.That(ElementKinds.ValueOf(carousel)).IsEqualTo(Three);
        await Assert.That(ElementKinds.TakesKeyboard(carousel)).IsTrue();
        await Assert.That(empty.SelectedIndex).IsEqualTo(Three);
        await Assert.That(empty.SelectedItem).IsNull();
        await Assert.That(off.SelectedIndex).IsEqualTo(0);
        await Assert.That(ElementCarousels.RoleOf(new Label())).IsNull();
        await Assert.That(ElementCarousels.ValueOf(new Label())).IsNull();
        await Assert.That(ElementCarousels.Click(TestLookOf(), new Label(), 0, 0)).IsFalse();
        await Assert.That(ElementCarousels.Hover(TestLookOf(), new Label(), 0, 0)).IsFalse();
    }

    /// <summary>Draws carousels with dots, with numbers for many children, and disabled, into the gallery for review.</summary>
    /// <param name="cancellationToken">The test's cancellation.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Gallery_DrawsCarousels(CancellationToken cancellationToken)
    {
        using var frame = new CpuFrame(Width, Height);
        using var root = new Column();
        var dots = Children(Three);
        dots.SelectedIndex = 1;
        root.Add(dots);
        var numbers = Children(Many);
        numbers.SelectedIndex = Many - Three;
        root.Add(numbers);
        var off = Children(Three);
        off.IsEnabled = false;
        root.Add(off);
        using var host = await ElementsGallery.DrawAsync(frame, Theming.SoftPalettes.Light, "elements-carousels.png", root, cancellationToken);
        var strip = ElementCarousels.StripOf(host.Look, numbers);

        await Assert.That(CarouselPainter.PartAt(host.Look, strip, Many, strip.X + (strip.Width / (1 + 1)))).IsEqualTo(CarouselPainter.None);
        await Assert.That(dots.Bounds.Height).IsGreaterThan(0);
    }

    /// <summary>Checks any moves on any carousel keep the child shown within the children and signal only real moves.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyMoves_StayWithinTheChildren()
    {
        var moves = Gen.Select(Gen.Bool, Fuzzing.FuzzInputs.Key, Gen.Int[-MostSteps, MostSteps], static (go, key, index) => new CarouselMove(go, key, index));
        Gen.Select(Gen.Int[0, MostSteps], Gen.Bool, moves.Array[0, MostSteps]).Sample(static (count, looping, plan) =>
        {
            using var carousel = Children(count);
            carousel.IsLooping = looping;
            var signals = 0;
            using var watch = carousel.SelectedIndexChanged.SubscribeSafe(_ => signals++);
            var moved = 0;
            foreach (var move in plan)
            {
                var before = carousel.SelectedIndex;
                if (move.Go)
                {
                    carousel.GoTo(move.Index);
                }
                else
                {
                    _ = ElementCarousels.Key(carousel, move.Key);
                }

                moved += carousel.SelectedIndex == before ? 0 : 1;
                if (count > 0 && carousel.SelectedIndex >= count)
                {
                    return false;
                }
            }

            return signals == moved;
        });
    }

    /// <summary>Gets the x of a dot's centre.</summary>
    /// <param name="look">The look.</param>
    /// <param name="strip">The strip.</param>
    /// <param name="count">The number of dots.</param>
    /// <param name="dot">The dot.</param>
    /// <returns>The x.</returns>
    private static double DotX(ControlLook look, in Core.Layout.LayoutRect strip, int count, int dot)
    {
        var pitch = look.Metrics.Spacing * (double)Three;
        var start = strip.X + ((strip.Width - (pitch * count)) / (1 + 1));
        return start + (pitch * dot) + (pitch / (1 + 1));
    }

    /// <summary>Gets a look for checks that draw nothing.</summary>
    /// <returns>The look.</returns>
    private static ControlLook TestLookOf()
    {
        using var frame = new CpuFrame(Width, Height);
        return TestLook.For(frame.Shapes);
    }

    /// <summary>Makes a carousel of labelled children.</summary>
    /// <param name="count">The number of children.</param>
    /// <returns>The carousel.</returns>
    private static Carousel Children(int count)
    {
        var carousel = new Carousel();
        for (var i = 0; i < count; i++)
        {
            carousel.Add(new Label { Text = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"Slide {i}") });
        }

        return carousel;
    }

    /// <summary>One move of a property case.</summary>
    /// <param name="Go">Whether it goes to a child, rather than pressing a key.</param>
    /// <param name="Key">The key pressed.</param>
    /// <param name="Index">The child gone to.</param>
    private sealed record CarouselMove(bool Go, Key Key, int Index);
}
