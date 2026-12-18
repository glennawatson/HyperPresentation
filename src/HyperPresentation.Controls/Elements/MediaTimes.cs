// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

namespace HyperPresentation.Controls.Elements;

/// <summary>Writes and scales the times of a <see cref="MediaBar"/>: whole seconds as <c>m:ss</c> or <c>h:mm:ss</c>, and shares of a duration.</summary>
public static class MediaTimes
{
    /// <summary>The most characters <see cref="Format"/> writes, for any number of seconds: sixteen digits of hours, two of minutes and seconds, and two colons.</summary>
    /// <remarks>Internal: a public constant is copied into callers.</remarks>
    internal const int MostChars = 22;

    /// <summary>The seconds in an hour; a time of this long or more is written with hours.</summary>
    /// <remarks>Internal: a public constant is copied into callers.</remarks>
    internal const long SecondsPerHour = 3600;

    /// <summary>The seconds in a minute.</summary>
    private const long SecondsPerMinute = 60;

    /// <summary>The parts of a spoken time: hours, minutes and seconds.</summary>
    private const int ThreeParts = 3;

    /// <summary>The base the digits are written in.</summary>
    private const long Ten = 10;

    /// <summary>The digits a minute or second takes.</summary>
    private const int TwoDigits = 2;

    /// <summary>The character that stands for the digit 0.</summary>
    private const char Zero = '0';

    /// <summary>Writes whole seconds as <c>m:ss</c>, or <c>h:mm:ss</c> when asked, with no allocation.</summary>
    /// <param name="destination">Where to write; 22 characters are always enough.</param>
    /// <param name="seconds">The seconds; less than 0 is written as 0.</param>
    /// <param name="hours">Whether to write the hours.</param>
    /// <returns>The characters written.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The destination is shorter than 22 characters.</exception>
    public static int Format(Span<char> destination, long seconds, bool hours)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(destination.Length, MostChars, nameof(destination));
        var total = Math.Max(0, seconds);
        var written = 0;
        if (hours)
        {
            written += Write(destination, total / SecondsPerHour, 1);
            destination[written] = ':';
            written++;
            total %= SecondsPerHour;
        }

        written += Write(destination[written..], total / SecondsPerMinute, hours ? TwoDigits : 1);
        destination[written] = ':';
        written++;
        return written + Write(destination[written..], total % SecondsPerMinute, TwoDigits);
    }

    /// <summary>Writes whole seconds in words, such as "1 minute 23 seconds"; a part that is 0 is left out, and 0 seconds is "0 seconds".</summary>
    /// <param name="seconds">The seconds; less than 0 is written as 0.</param>
    /// <param name="hour">The word for an hour; an "s" is added to it for any number but 1.</param>
    /// <param name="minute">The word for a minute; an "s" is added to it for any number but 1.</param>
    /// <param name="second">The word for a second; an "s" is added to it for any number but 1.</param>
    /// <returns>The words.</returns>
    public static string Spoken(long seconds, string hour, string minute, string second)
    {
        ArgumentNullException.ThrowIfNull(hour);
        ArgumentNullException.ThrowIfNull(minute);
        ArgumentNullException.ThrowIfNull(second);
        var total = Math.Max(0, seconds);
        var hours = total / SecondsPerHour;
        var minutes = total % SecondsPerHour / SecondsPerMinute;
        var rest = total % SecondsPerMinute;
        if (total == 0)
        {
            return Part(0, second);
        }

        var words = new List<string>(ThreeParts);
        AddPart(words, hours, hour);
        AddPart(words, minutes, minute);
        AddPart(words, rest, second);
        return string.Join(' ', words);
    }

    /// <summary>Gets the whole seconds of a time, rounded down, with a time before 0 as 0.</summary>
    /// <param name="time">The time.</param>
    /// <returns>The seconds.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static long WholeSeconds(TimeSpan time) => Math.Max(0, time.Ticks / TimeSpan.TicksPerSecond);

    /// <summary>Gets the time a share of a duration is.</summary>
    /// <param name="duration">The duration.</param>
    /// <param name="fraction">The share; kept between 0 and 1, and NaN is 0.</param>
    /// <returns>The time, never longer than the duration.</returns>
    public static TimeSpan Scale(TimeSpan duration, double fraction)
    {
        var share = double.IsNaN(fraction) ? 0 : Math.Clamp(fraction, 0, 1);
        var most = Math.Max(0, duration.Ticks);

        // A double cannot hold every tick of a long, so the end is not worked out.
        return TimeSpan.FromTicks(share >= 1 ? most : Math.Min(most, (long)(share * most)));
    }

    /// <summary>Gets the time a number of seconds from a position, kept between 0 and the duration.</summary>
    /// <param name="position">The position to move from.</param>
    /// <param name="duration">The duration.</param>
    /// <param name="seconds">The seconds to move by, less than 0 to go back; a value that is not finite moves nowhere.</param>
    /// <returns>The time.</returns>
    public static TimeSpan Moved(TimeSpan position, TimeSpan duration, double seconds)
    {
        // The arithmetic is exact: a double cannot hold every tick of a long.
        var delta = double.IsFinite(seconds) ? (long)(seconds * TimeSpan.TicksPerSecond) : 0;
        return TimeSpan.FromTicks((long)Int128.Clamp((Int128)position.Ticks + delta, 0, Math.Max(0, duration.Ticks)));
    }

    /// <summary>Adds a part of a time to a list when it is not 0.</summary>
    /// <param name="words">The list.</param>
    /// <param name="value">The number of the unit.</param>
    /// <param name="unit">The unit's word.</param>
    private static void AddPart(List<string> words, long value, string unit)
    {
        if (value > 0)
        {
            words.Add(Part(value, unit));
        }
    }

    /// <summary>Writes a number and its unit, with an "s" on the unit unless the number is 1.</summary>
    /// <param name="value">The number.</param>
    /// <param name="unit">The unit's word.</param>
    /// <returns>The words.</returns>
    private static string Part(long value, string unit) => value == 1 ? $"{value} {unit}" : $"{value} {unit}s";

    /// <summary>Writes a number, padded with zeros to a least number of digits.</summary>
    /// <param name="destination">Where to write.</param>
    /// <param name="value">The number, not negative.</param>
    /// <param name="least">The fewest digits.</param>
    /// <returns>The digits written.</returns>
    private static int Write(Span<char> destination, long value, int least)
    {
        var digits = Math.Max(least, Digits(value));
        var remaining = value;
        for (var i = digits - 1; i >= 0; i--)
        {
            destination[i] = (char)(Zero + (int)(remaining % Ten));
            remaining /= Ten;
        }

        return digits;
    }

    /// <summary>Counts the digits of a number; 0 has none.</summary>
    /// <param name="value">The number.</param>
    /// <returns>The digits.</returns>
    private static int Digits(long value)
    {
        var count = 0;
        for (var rest = value; rest > 0; rest /= Ten)
        {
            count++;
        }

        return count;
    }
}
