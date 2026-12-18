// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a carousel shows one of its children, and goes round the end or stops there as it is set to.</summary>
public sealed class CarouselMemberTests
{
    /// <summary>The number of slides in the example tests.</summary>
    private const int Slides = 3;

    /// <summary>The most slides the fuzz test makes.</summary>
    private const int MostSlides = 6;

    /// <summary>The most steps in one fuzz case.</summary>
    private const int MostSteps = 16;

    /// <summary>The place of the last slide.</summary>
    private const int LastSlide = Slides - 1;

    /// <summary>The largest move the fuzz test makes either way.</summary>
    private const int LargestMove = 30;

    /// <summary>Verifies that a carousel starts on its first child.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_StartsOnTheFirstChild()
    {
        using var carousel = Make(Slides, false);

        using (Assert.Multiple())
        {
            await Assert.That(carousel.SelectedIndex).IsEqualTo(0);
            await Assert.That(carousel.SelectedItem).IsSameReferenceAs(carousel.Children[0]);
            await Assert.That(carousel.Shows(carousel.Children[0])).IsTrue();
            await Assert.That(carousel.Shows(carousel.Children[1])).IsFalse();
        }
    }

    /// <summary>Verifies that going past the last slide stops there, and going back past the first stops there.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Next_AndPrevious_StopAtTheEndsWhenNotLooping()
    {
        using var carousel = Make(Slides, false);

        carousel.Previous();
        var first = carousel.SelectedIndex;
        carousel.GoTo(LastSlide);
        carousel.Next();

        using (Assert.Multiple())
        {
            await Assert.That(first).IsEqualTo(0);
            await Assert.That(carousel.SelectedIndex).IsEqualTo(LastSlide);
        }
    }

    /// <summary>Verifies that going past either end comes round to the other end when looping.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Next_AndPrevious_GoRoundWhenLooping()
    {
        using var carousel = Make(Slides, true);

        carousel.Previous();
        var wrappedBack = carousel.SelectedIndex;
        carousel.Next();

        using (Assert.Multiple())
        {
            await Assert.That(wrappedBack).IsEqualTo(LastSlide);
            await Assert.That(carousel.SelectedIndex).IsEqualTo(0);
        }
    }

    /// <summary>Verifies that going to a slide signals it once, and going to the slide already shown signals nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GoTo_SignalsEachNewSlideOnce()
    {
        using var carousel = Make(Slides, false);
        var seen = new List<int>();
        using var watch = carousel.SelectedIndexChanged.SubscribeSafe(seen.Add);

        carousel.GoTo(0);
        carousel.GoTo(LastSlide);
        carousel.GoTo(LastSlide);

        await Assert.That(seen).IsEquivalentTo([LastSlide]);
    }

    /// <summary>Verifies that after any run of moves on a carousel of any size, the slide shown is one of its children and follows a plain model.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyMoves_FollowAPlainModel()
    {
        var cases = 0;
        Gen.Select(Gen.Int[1, MostSlides], Gen.Bool, Gen.Int[-LargestMove, LargestMove].Array[0, MostSteps]).Sample(
            (count, looping, moves) =>
            {
                _ = Interlocked.Increment(ref cases);
                using var carousel = Make(count, looping);
                var expected = 0;
                foreach (var move in moves)
                {
                    carousel.GoTo(move);
                    expected = looping ? ((move % count) + count) % count : Math.Clamp(move, 0, count - 1);
                    if (carousel.SelectedIndex != expected || carousel.SelectedItem != carousel.Children[expected])
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that keys and clicks keep the slide shown on a child of the carousel.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsTheSlideOnAChild() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => Make(Slides, true),
            static carousel => carousel.SelectedIndex >= 0 && carousel.SelectedIndex < carousel.Children.Count)).IsTrue();

    /// <summary>Makes a carousel of labels.</summary>
    /// <param name="count">The number of slides.</param>
    /// <param name="looping">Whether it goes round the end.</param>
    /// <returns>The carousel.</returns>
    private static Carousel Make(int count, bool looping)
    {
        var carousel = new Carousel { IsLooping = looping };
        for (var index = 0; index < count; index++)
        {
            carousel.Add(new Label { Text = $"Slide {index}" });
        }

        return carousel;
    }
}
