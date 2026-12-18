// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks how a media bar writes times and moves positions.</summary>
public sealed class MediaTimesTests
{
    /// <summary>The seconds in a minute.</summary>
    private const int Minute = 60;

    /// <summary>The word for an hour.</summary>
    private const string HourWord = "hour";

    /// <summary>The word for a minute.</summary>
    private const string MinuteWord = "minute";

    /// <summary>The word for a second.</summary>
    private const string SecondWord = "second";

    /// <summary>The words of a spoken part: its number and its unit.</summary>
    private const int WordsPerPart = 2;

    /// <summary>The seconds in an hour.</summary>
    private const int Hour = 3600;

    /// <summary>The longest duration the generators make, in seconds: a hundred hours.</summary>
    private const long LongestSeconds = 360_000;

    /// <summary>The digits of the seconds in a written time.</summary>
    private const int TwoDigits = 2;

    /// <summary>The parts of a time written with hours.</summary>
    private const int WithHours = 3;

    /// <summary>The parts of a time written without hours.</summary>
    private const int WithoutHours = 2;

    /// <summary>A time that is almost two seconds, in milliseconds.</summary>
    private const int AlmostTwoSeconds = 1999;

    /// <summary>A duration of about a hundred years, in ticks, which a double cannot hold exactly.</summary>
    private const long YearsOfTicks = 31_085_194_968_878_001;

    /// <summary>A few seconds.</summary>
    private const int FewSeconds = 3;

    /// <summary>Verifies the times are written as minutes and seconds, or with hours when asked.</summary>
    /// <param name="seconds">The seconds.</param>
    /// <param name="hours">Whether to write hours.</param>
    /// <param name="expected">The text.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0L, false, "0:00")]
    [Arguments(5L, false, "0:05")]
    [Arguments(83L, false, "1:23")]
    [Arguments(3599L, false, "59:59")]
    [Arguments(6000L, false, "100:00")]
    [Arguments(0L, true, "0:00:00")]
    [Arguments(125L, true, "0:02:05")]
    [Arguments(3725L, true, "1:02:05")]
    [Arguments(360_000L, true, "100:00:00")]
    [Arguments(-5L, false, "0:00")]
    [Arguments(-5L, true, "0:00:00")]
    public async Task Format_WritesTheTime(long seconds, bool hours, string expected) =>
        await Assert.That(Written(seconds, hours)).IsEqualTo(expected);

    /// <summary>Verifies the longest time still fits the space the writer promises.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Format_OfTheLongestTime_FitsTheBuffer()
    {
        var text = Written(long.MaxValue, true);
        var rest = long.MaxValue % Hour;
        var expected = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{long.MaxValue / Hour}:{rest / Minute:D2}:{rest % Minute:D2}");

        await Assert.That(text.Length).IsLessThanOrEqualTo(MediaTimes.MostChars);
        await Assert.That(text).IsEqualTo(expected);
    }

    /// <summary>
    /// Verifies a destination shorter than the promised size is refused. The fuzz tests found it failing with an index error instead.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Format_WithADestinationThatIsTooShort_Refuses() =>
        await Assert.That(static () => MediaTimes.Format(new char[MediaTimes.MostChars - 1], 0, false)).Throws<ArgumentOutOfRangeException>();

    /// <summary>Verifies any seconds read back from their text as the same seconds, in whichever form was written.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Format_ReadsBackAsTheSameSeconds()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Long[0, long.MaxValue], Gen.Bool).Sample(
            (seconds, hours) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                Span<char> text = stackalloc char[MediaTimes.MostChars];
                var length = MediaTimes.Format(text, seconds, hours);
                var parts = text[..length].ToString().Split(':');
                var minutes = long.Parse(parts[^TwoDigits], System.Globalization.CultureInfo.InvariantCulture);
                var read = (minutes * Minute) + long.Parse(parts[^1], System.Globalization.CultureInfo.InvariantCulture);
                read += hours ? long.Parse(parts[0], System.Globalization.CultureInfo.InvariantCulture) * Hour : 0;
                var shape = parts.Length == (hours ? WithHours : WithoutHours) && parts[^1].Length == TwoDigits;
                return shape && read == seconds && length <= MediaTimes.MostChars;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies whole seconds round down and a time before 0 is 0.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WholeSeconds_RoundsDown()
    {
        await Assert.That(MediaTimes.WholeSeconds(TimeSpan.FromMilliseconds(AlmostTwoSeconds))).IsEqualTo(1);
        await Assert.That(MediaTimes.WholeSeconds(TimeSpan.FromSeconds(-FewSeconds))).IsEqualTo(0);
        await Assert.That(MediaTimes.WholeSeconds(TimeSpan.MaxValue)).IsEqualTo(TimeSpan.MaxValue.Ticks / TimeSpan.TicksPerSecond);
    }

    /// <summary>
    /// Verifies the whole of a very long duration is exactly the duration. The fuzz tests found it a few ticks short, as a double
    /// cannot hold every tick of a duration of many years.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Scale_OfTheWholeOfAVeryLongDuration_IsTheDuration()
    {
        var duration = TimeSpan.FromTicks(YearsOfTicks);

        await Assert.That(MediaTimes.Scale(duration, 1)).IsEqualTo(duration);
    }

    /// <summary>Verifies a share of a duration is within it, grows with the share, and is 0 and all of it at the ends.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Scale_StaysWithinTheDurationAndGrowsWithTheShare()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Long[-1, long.MaxValue], Gen.Double.Special, Gen.Double.Special).Sample(
            (ticks, first, second) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var duration = TimeSpan.FromTicks(ticks);
                var low = MediaTimes.Scale(duration, Math.Min(first, second));
                var high = MediaTimes.Scale(duration, Math.Max(first, second));
                var most = Math.Max(0, ticks);
                var ends = MediaTimes.Scale(duration, 0) == TimeSpan.Zero && MediaTimes.Scale(duration, 1) == TimeSpan.FromTicks(most);
                var inside = low >= TimeSpan.Zero && high <= TimeSpan.FromTicks(most);
                return ends && inside && (double.IsNaN(first) || double.IsNaN(second) || low <= high);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies a move by seconds lands within the duration, goes the way asked, and moves nowhere for seconds that are not numbers.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Moved_StaysWithinTheDurationAndGoesTheWayAsked()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Long[0, LongestSeconds], Gen.Long[0, LongestSeconds], Gen.Double.Special).Sample(
            (place, length, seconds) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var duration = TimeSpan.FromSeconds(length);
                var position = TimeSpan.FromSeconds(Math.Min(place, length));
                var moved = MediaTimes.Moved(position, duration, seconds);
                var within = moved >= TimeSpan.Zero && moved <= duration;
                var forward = seconds >= 0 ? moved >= position : moved <= position;
                return within && (double.IsFinite(seconds) ? forward : moved == position);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies a move is kept within a duration that is not known.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Moved_WithNoDuration_StaysAtZero() =>
        await Assert.That(MediaTimes.Moved(TimeSpan.FromSeconds(Minute), TimeSpan.FromSeconds(-1), 1)).IsEqualTo(TimeSpan.Zero);

    /// <summary>Verifies the words of a time: a part that is 1 is singular, a part that is 0 is left out, and nothing at all is 0 seconds.</summary>
    /// <param name="seconds">The seconds.</param>
    /// <param name="expected">The words.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0, "0 seconds")]
    [Arguments(-5, "0 seconds")]
    [Arguments(1, "1 second")]
    [Arguments(Minute, "1 minute")]
    [Arguments(Hour, "1 hour")]
    [Arguments(Hour + Minute + 1, "1 hour 1 minute 1 second")]
    [Arguments((2 * Hour) + 2, "2 hours 2 seconds")]
    [Arguments(83, "1 minute 23 seconds")]
    public async Task Spoken_WritesTheWords(long seconds, string expected) =>
        await Assert.That(MediaTimes.Spoken(seconds, HourWord, MinuteWord, SecondWord)).IsEqualTo(expected);

    /// <summary>Verifies a missing unit word is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Spoken_WithAMissingWord_Refuses()
    {
        await Assert.That(static () => MediaTimes.Spoken(1, null!, MinuteWord, SecondWord)).Throws<ArgumentNullException>();
        await Assert.That(static () => MediaTimes.Spoken(1, HourWord, null!, SecondWord)).Throws<ArgumentNullException>();
        await Assert.That(static () => MediaTimes.Spoken(1, HourWord, MinuteWord, null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies the numbers in the words of any time add back up to the seconds.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Spoken_AddsBackToTheSeconds()
    {
        var checkedCases = 0;
        Gen.Long[0, long.MaxValue].Sample(
            seconds =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var parts = MediaTimes.Spoken(seconds, HourWord, MinuteWord, SecondWord).Split(' ');
                var total = 0L;
                for (var i = 0; i < parts.Length; i += WordsPerPart)
                {
                    total += long.Parse(parts[i], System.Globalization.CultureInfo.InvariantCulture) * SecondsOf(parts[i + 1]);
                }

                return total == seconds;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Gets the seconds in the unit a spoken part ends in.</summary>
    /// <param name="unit">The unit's word, with an "s" when plural.</param>
    /// <returns>The seconds.</returns>
    private static long SecondsOf(string unit)
    {
        if (unit.StartsWith(HourWord, StringComparison.Ordinal))
        {
            return Hour;
        }

        return unit.StartsWith(MinuteWord, StringComparison.Ordinal) ? Minute : 1;
    }

    /// <summary>Writes seconds into a buffer of the promised size.</summary>
    /// <param name="seconds">The seconds.</param>
    /// <param name="hours">Whether to write hours.</param>
    /// <returns>The text written.</returns>
    private static string Written(long seconds, bool hours)
    {
        Span<char> text = stackalloc char[MediaTimes.MostChars];
        return text[..MediaTimes.Format(text, seconds, hours)].ToString();
    }
}
