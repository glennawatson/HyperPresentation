// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks the helpers that measure, draw and describe the rings, meters, badges, empty states and icons that show feedback.</summary>
public sealed class ElementFeedbackFuzzTests
{
    /// <summary>The side of the window the elements are shown in.</summary>
    private const int Side = 120;

    /// <summary>One half.</summary>
    private const double Half = 0.5;

    /// <summary>The highest number of a kind of notice.</summary>
    private const int MostNoticeKind = 4;

    /// <summary>The kinds of element made.</summary>
    private enum FeedbackKind
    {
        /// <summary>A progress ring.</summary>
        Ring = 0,

        /// <summary>A meter.</summary>
        Meter = 1,

        /// <summary>A badge.</summary>
        Badge = 2,

        /// <summary>An empty state.</summary>
        Empty = 3,

        /// <summary>An icon.</summary>
        Icon = 4,

        /// <summary>A label, which is not feedback.</summary>
        Label = 5,
    }

    /// <summary>Gets any state of a control, including combinations and bits that are none of the named ones.</summary>
    private static Gen<ControlState> States { get; } = Gen.Int.Select(static bits => (ControlState)bits);

    /// <summary>Verifies the level of a meter is an error from its critical level, a warning from its warning level, and success otherwise, whatever the numbers, NaN included.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task LevelOf_AnyMeter_FollowsTheLevelsInOrder()
    {
        var checkedCases = 0;
        Gen.Select(FuzzValues.Double, FuzzValues.Double, FuzzValues.Double, FuzzValues.Double).Sample(
            (value, maximum, warning, critical) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var meter = new Meter { Maximum = maximum, Warning = warning, Critical = critical, Value = value };
                var expected = InfoKind.Success;
                if (meter.Value >= critical)
                {
                    expected = InfoKind.Error;
                }
                else if (meter.Value >= warning)
                {
                    expected = InfoKind.Warning;
                }

                return ElementFeedback.LevelOf(meter) == expected && meter.Fraction is >= 0 and <= 1;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies the role, name and value a screen reader gets match each kind of element, and that elements of other kinds are left to others.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Describing_AnyElement_NamesWhatItShows()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Enum<FeedbackKind>(), FuzzValues.Text, FuzzValues.Text, FuzzValues.Double).Sample(
            (kind, first, second, number) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var element = Make(kind, first, second, number);
                var role = ElementFeedback.RoleOf(element);
                var name = ElementFeedback.NameOf(element);
                var value = ElementFeedback.ValueOf(element);
                return element switch
                {
                    ProgressRing ring => role == AccessibleRole.ProgressBar && name == ring.Text && Equals(value, ring.Value),
                    Meter meter => role == AccessibleRole.ProgressBar && name == meter.Text && Equals(value, meter.Fraction),
                    Badge badge => role == AccessibleRole.Label && name == badge.Text && value is null,
                    Icon icon => role == AccessibleRole.Image && name == icon.Description && value is null,
                    EmptyState empty => role == AccessibleRole.Label && name == (empty.Message.Length == 0 ? empty.Title : $"{empty.Title}. {empty.Message}") && value is null,
                    _ => role is null && name is null && value is null,
                };
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies each kind of element is measured to a size that is not negative, other kinds are not measured, and every state draws.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task MeasuringAndDrawing_AnyElementAndState_IsSafe()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Enum<FeedbackKind>(), FuzzValues.Text, FuzzValues.Text, FuzzValues.Double, States).Sample(
            (kind, first, second, number, state) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var element = Make(kind, first, second, number);
                using var driver = new ElementDriver(element, Side, Side);
                driver.Paint();
                var look = driver.Host.Look;
                var size = ElementFeedback.Measure(look, element);
                using var pass = driver.Frame.Backend.BeginFrame();
                var drawn = ElementFeedback.Draw(pass, look, element, state);
                var known = element is ProgressRing or Meter or Badge or EmptyState or Icon;
                return known == drawn && known == size.HasValue && (size is not { } measured || (measured.Width >= 0 && measured.Height >= 0));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Makes an element of a kind, with text and a number from the generator.</summary>
    /// <param name="kind">The kind; one past the last feedback kind makes a label, which is not feedback.</param>
    /// <param name="first">A text.</param>
    /// <param name="second">Another text.</param>
    /// <param name="number">A number.</param>
    /// <returns>The element.</returns>
    private static IElement Make(FeedbackKind kind, string? first, string? second, double number) => kind switch
    {
        FeedbackKind.Ring => new ProgressRing { Text = first!, Value = number },
        FeedbackKind.Meter => new Meter { Text = first!, Maximum = number, Value = number * Half },
        FeedbackKind.Badge => new Badge { Text = first!, Kind = (InfoKind)(int)Math.Clamp(double.IsNaN(number) ? 0 : number, -1, MostNoticeKind) },
        FeedbackKind.Empty => new EmptyState { Title = first!, Message = second! },
        FeedbackKind.Icon => new Icon { IconName = first!, Description = second!, IsLarge = number > 0 },
        _ => new Label { Text = first! },
    };
}
