// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Globalization;

namespace HyperPresentation.App.Description;

/// <summary>Judges the values of <c>app.ui.json</c> by what each system accepts.</summary>
public static class AppRules
{
    /// <summary>The longest id, the D-Bus limit for a bus name
    /// (<see href="https://dbus.freedesktop.org/doc/dbus-specification.html#message-protocol-names"/>).</summary>
    private const int LongestId = 255;

    /// <summary>The longest name part of a media type (<see href="https://www.rfc-editor.org/rfc/rfc6838#section-4.2"/>).</summary>
    private const int LongestMediaName = 127;

    /// <summary>The longest subtag of a language tag (<see href="https://www.rfc-editor.org/rfc/rfc5646#section-2.1"/>).</summary>
    private const int LongestSubtag = 8;

    /// <summary>The fewest numbers of a version.</summary>
    private const int FewestVersionParts = 2;

    /// <summary>The most numbers of a version, the four of a Windows version resource.</summary>
    private const int MostVersionParts = 4;

    /// <summary>The length of a colour written without its alpha.</summary>
    private const int SolidColorLength = 7;

    /// <summary>The length of a colour written with its alpha.</summary>
    private const int ColorLength = 9;

    /// <summary>The alpha of a solid colour.</summary>
    private const uint Opaque = 0xFF000000;

    /// <summary>The first number of the oldest macOS an app may run on.</summary>
    private const int OldestMacSystem = 26;

    /// <summary>Gets whether text is one line with no control characters.</summary>
    /// <param name="text">The text.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    public static bool IsOneLine(string text)
    {
        foreach (var character in text)
        {
            if (char.IsControl(character) || character is '\u2028' or '\u2029')
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Gets whether text is a reverse domain name every system takes: two or more parts of letters, digits, <c>-</c> and
    /// <c>_</c>, none starting with a digit, as D-Bus and desktop entries require.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    public static bool IsId(string text)
    {
        var parts = text.Split('.');
        if (text.Length > LongestId || parts.Length < FewestVersionParts)
        {
            return false;
        }

        foreach (var part in parts)
        {
            if (part.Length == 0 || IsDigit(part[0]) || !All(part, static character => IsLetterOrDigit(character) || character is '-' or '_'))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Gets whether text can be a macOS bundle identifier: letters, digits, <c>-</c> and <c>.</c>.</summary>
    /// <param name="text">The text.</param>
    /// <returns><see langword="true"/> when it can.</returns>
    public static bool IsBundleIdentifier(string text) => All(text, static character => IsLetterOrDigit(character) || character is '-' or '.') && text.Length > 0;

    /// <summary>Gets a build's version without the metadata after its plus sign, such as a commit's hash.</summary>
    /// <param name="text">The version, such as "1.2.0-alpha.3+abc".</param>
    /// <returns>The version a person is shown, such as "1.2.0-alpha.3".</returns>
    public static string ReleaseVersion(string text)
    {
        var metadata = text.IndexOf('+');
        return metadata < 0 ? text : text.AsSpan(0, metadata).ToString();
    }

    /// <summary>Gets the numbers of a build's version, which is all some system files take.</summary>
    /// <param name="text">The version, such as "1.2.0-alpha.3+abc".</param>
    /// <returns>The numbers, such as "1.2.0".</returns>
    public static string NumericVersion(string text)
    {
        var release = ReleaseVersion(text);
        var label = release.IndexOf('-');
        return label < 0 ? release : release.AsSpan(0, label).ToString();
    }

    /// <summary>Gets whether text is a version of macOS an app may name as its oldest: 26.0 or later.</summary>
    /// <param name="text">The text.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    public static bool IsMacSystemVersion(string text) =>
        IsVersion(text) && ushort.Parse(text.Split('.')[0], CultureInfo.InvariantCulture) >= OldestMacSystem;

    /// <summary>Gets whether text is two to four numbers from 0 to 65535 with dots between.</summary>
    /// <param name="text">The text.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    public static bool IsVersion(string text)
    {
        var parts = text.Split('.');
        if (parts.Length < FewestVersionParts || parts.Length > MostVersionParts)
        {
            return false;
        }

        foreach (var part in parts)
        {
            if (part.Length == 0 || !All(part, IsDigit) || !ushort.TryParse(part, out _))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Gets whether text is shaped like a BCP 47 language tag.</summary>
    /// <param name="text">The text.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    public static bool IsLanguage(string text)
    {
        var parts = text.Split('-');
        if (parts[0].Length < FewestVersionParts || !All(parts[0], IsLetter))
        {
            return false;
        }

        foreach (var part in parts)
        {
            if (part.Length == 0 || part.Length > LongestSubtag || !All(part, IsLetterOrDigit))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Gets whether text is a file extension: a dot, then letters, digits, <c>-</c> or <c>_</c>, perhaps dotted.</summary>
    /// <param name="text">The text.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    public static bool IsExtension(string text) =>
        text.Length > 1
        && text[0] == '.'
        && !text.AsSpan().EndsWith(".".AsSpan(), StringComparison.Ordinal)
        && All(text, static character => IsLetterOrDigit(character) || character is '.' or '-' or '_');

    /// <summary>Gets whether text names a type: identifiers of letters, digits and <c>_</c> joined by dots, none starting with a digit.</summary>
    /// <param name="text">The text.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    public static bool IsTypeName(string text)
    {
        foreach (var part in text.Split('.'))
        {
            if (part.Length == 0 || char.IsDigit(part[0]) || !All(part, static character => char.IsLetterOrDigit(character) || character == '_'))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Gets whether text is a media type with a type and a subtype.</summary>
    /// <param name="text">The text.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    public static bool IsMediaType(string text)
    {
        var parts = text.Split('/');
        return parts.Length == FewestVersionParts && IsMediaName(parts[0]) && IsMediaName(parts[1]);
    }

    /// <summary>Gets whether text is a link scheme: a letter, then letters, digits, <c>+</c>, <c>-</c> or <c>.</c>, all lower case.</summary>
    /// <param name="text">The text.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    public static bool IsScheme(string text) =>
        text.Length > 0
        && text[0] is >= 'a' and <= 'z'
        && All(text, static character => character is >= 'a' and <= 'z' or >= '0' and <= '9' or '+' or '-' or '.');

    /// <summary>Gets whether a scheme belongs to the system or the web browser, so no app may claim it.</summary>
    /// <param name="scheme">The scheme.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    public static bool IsReservedScheme(string scheme) => scheme is "file" or "http" or "https" or "data" or "about" or "javascript";

    /// <summary>Reads a colour written as <c>#RRGGBB</c> or <c>#AARRGGBB</c>.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The colour as 0xAARRGGBB, solid when no alpha is written, or <see langword="null"/> when the text is no colour.</returns>
    public static uint? ColorOf(string text)
    {
        if ((text.Length != SolidColorLength && text.Length != ColorLength) || text[0] != '#')
        {
            return null;
        }

        var digits = text.AsSpan(1).ToString();
        if (!uint.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var argb))
        {
            return null;
        }

        return text.Length == SolidColorLength ? Opaque | argb : argb;
    }

    /// <summary>Gets whether a character of a media type's name is one RFC 6838 allows.</summary>
    /// <param name="name">The name.</param>
    /// <returns><see langword="true"/> when the whole name is allowed.</returns>
    private static bool IsMediaName(string name) =>
        name.Length > 0
        && name.Length <= LongestMediaName
        && IsLetterOrDigit(name[0])
        && All(name, static character => IsLetterOrDigit(character) || "!#$&-^_.+".AsSpan().IndexOf(character) >= 0);

    /// <summary>Gets whether every character passes a test.</summary>
    /// <param name="text">The text.</param>
    /// <param name="test">The test.</param>
    /// <returns><see langword="true"/> when all do.</returns>
    private static bool All(string text, Func<char, bool> test)
    {
        foreach (var character in text)
        {
            if (!test(character))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Gets whether a character is an ASCII letter.</summary>
    /// <param name="character">The character.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    private static bool IsLetter(char character) => character is >= 'a' and <= 'z' or >= 'A' and <= 'Z';

    /// <summary>Gets whether a character is an ASCII digit.</summary>
    /// <param name="character">The character.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    private static bool IsDigit(char character) => character is >= '0' and <= '9';

    /// <summary>Gets whether a character is an ASCII letter or digit.</summary>
    /// <param name="character">The character.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    private static bool IsLetterOrDigit(char character) => IsLetter(character) || IsDigit(character);
}
