// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Rendering.Metal.ObjectiveC;
using HyperPresentation.Testing;

namespace HyperPresentation.Platform.MacOS.Tests;

/// <summary>What VoiceOver's actions do to an element of the app.</summary>
public sealed class MacElementActionsTests
{
    /// <summary>The number of the node in the identifier test.</summary>
    private const int NodeNumber = 42;

    /// <summary>The highest number a value in a property takes.</summary>
    private const double Highest = 1000;

    /// <summary>The value the step tests start from.</summary>
    private const double Current = 5;

    /// <summary>The top of the range the step tests use.</summary>
    private const double Top = 10;

    /// <summary>A step of two.</summary>
    private const double TwoSteps = 2;

    /// <summary>The number a step of two up from the current one gives.</summary>
    private const double RaisedByTwo = 7;

    /// <summary>The number a tenth of the range down from the current one gives.</summary>
    private const double LoweredByATenth = 4;

    /// <summary>The left edge of the frame in the parent's space test.</summary>
    private const double ChildX = 30;

    /// <summary>The bottom edge of the frame in the parent's space test.</summary>
    private const double ChildY = 50;

    /// <summary>The width of the frame in the parent's space test.</summary>
    private const double ChildWidth = 10;

    /// <summary>The height of the frame in the parent's space test.</summary>
    private const double ChildHeight = 20;

    /// <summary>The left edge of the parent in the parent's space test.</summary>
    private const double ParentX = 10;

    /// <summary>The bottom edge of the parent in the parent's space test.</summary>
    private const double ParentY = 20;

    /// <summary>The width and height of the parent in the parent's space test.</summary>
    private const double ParentSize = 100;

    /// <summary>The distance of the frame from the parent's left edge, and its distance from the bottom, which are the same.</summary>
    private const double InsideX = 20;

    /// <summary>The distance of the frame from the parent's bottom edge.</summary>
    private const double InsideY = 30;

    /// <summary>The width of the element in the bounds test.</summary>
    private const int ElementWidth = 100;

    /// <summary>The height of the element and the caret in the bounds test.</summary>
    private const int LineHeight = 20;

    /// <summary>The left edge of the caret in the bounds test.</summary>
    private const int CaretLeft = 5;

    /// <summary>Verifies a node's number comes back from the identifier it was given, and no other text names a node.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Identifier_RoundTripsAndRefusesOtherText()
    {
        var read = MacElementActions.TryReadId(MacElementActions.IdentifierOf(NodeNumber), out var id);

        await Assert.That(read).IsTrue();
        await Assert.That(id).IsEqualTo(NodeNumber);
        await Assert.That(MacElementActions.TryReadId(null, out _)).IsFalse();
        await Assert.That(MacElementActions.TryReadId(string.Empty, out _)).IsFalse();
        await Assert.That(MacElementActions.TryReadId("other:3", out _)).IsFalse();
        await Assert.That(MacElementActions.TryReadId($"{MacElementActions.IdentifierOf(1)}x", out _)).IsFalse();
        await Assert.That(MacElementActions.TryReadId(MacElementActions.IdentifierOf(-1), out _)).IsFalse();
    }

    /// <summary>Verifies a press runs the first action, and an element with none cannot be pressed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Press_RunsTheFirstAction()
    {
        await Assert.That(MacElementActions.PressIndex([AccessibleActions.Click, AccessibleActions.Toggle])).IsEqualTo(0);
        await Assert.That(MacElementActions.PressIndex([])).IsEqualTo(-1);
        await Assert.That(static () => MacElementActions.PressIndex(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies a step moves by the value's step, and by a tenth of the range when it has none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Step_MovesByTheStepOrATenthOfTheRange()
    {
        var up = MacElementActions.TryStep(new(string.Empty, Current, 0, Top, TwoSteps), true, out var raised);
        var down = MacElementActions.TryStep(new(string.Empty, Current, 0, Top, 0), false, out var lowered);

        await Assert.That(up).IsTrue();
        await Assert.That(raised).IsEqualTo(RaisedByTwo);
        await Assert.That(down).IsTrue();
        await Assert.That(lowered).IsEqualTo(LoweredByATenth);
    }

    /// <summary>Verifies a step is refused at the end of the range, for a value that is only words and for no value.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Step_IsRefusedWhereTheValueCannotMove()
    {
        await Assert.That(MacElementActions.TryStep(new(string.Empty, Top, 0, Top, 1), true, out _)).IsFalse();
        await Assert.That(MacElementActions.TryStep(new(string.Empty, 0, 0, Top, 1), false, out _)).IsFalse();
        await Assert.That(MacElementActions.TryStep(AccessibleValue.Words("Red"), true, out _)).IsFalse();
        await Assert.That(MacElementActions.TryStep(null, true, out _)).IsFalse();
    }

    /// <summary>Verifies the frame in the parent's space is measured from the parent's corner and keeps its size.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task InParent_IsMeasuredFromTheParentsCorner()
    {
        CoreGraphicsRect child = new(ChildX, ChildY, ChildWidth, ChildHeight);
        CoreGraphicsRect parent = new(ParentX, ParentY, ParentSize, ParentSize);

        CoreGraphicsRect expected = new(InsideX, InsideY, ChildWidth, ChildHeight);

        await Assert.That(MacElementActions.InParent(child, parent)).IsEqualTo(expected);
    }

    /// <summary>Verifies an empty range at a caret gets the caret's box and any other range gets the element's.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BoundsForRange_IsTheCaretForAnEmptyRangeElseTheElement()
    {
        AccessibleBounds element = new(0, 0, ElementWidth, LineHeight);
        AccessibleBounds caret = new(CaretLeft, 0, 1, LineHeight);

        await Assert.That(MacElementActions.BoundsForRange(element, caret, true)).IsEqualTo(caret);
        await Assert.That(MacElementActions.BoundsForRange(element, caret, false)).IsEqualTo(element);
        await Assert.That(MacElementActions.BoundsForRange(element, null, true)).IsEqualTo(element);
    }

    /// <summary>Verifies, for any range value, that a step that moves keeps the number inside the range and changes it.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyStep_StaysInTheRange() =>
        Gen.Select(Gen.Double[0, Highest], Gen.Double[0, Highest], Gen.Double[0, Highest], Gen.Double[0, Highest], Gen.Bool).Sample(
            static (first, second, current, step, increase) =>
            {
                var low = Math.Min(first, second);
                var high = Math.Max(first, second);
                AccessibleValue value = new(string.Empty, Math.Clamp(current, low, high), low, high, step);
                var moved = MacElementActions.TryStep(value, increase, out var next);
                return !moved || (next >= low && next <= high && Math.Abs(next - value.Current) > 0);
            },
            iter: FuzzCounts.Iterations);
}
