// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.IO;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// The tests of the framework's format attributes, written out so the analyzer, which cannot call them on a symbol, refuses
/// exactly what they refuse. The tests compare each with the framework's own.
/// </summary>
internal static class TextFormats
{
    /// <summary>The extensions a file name attribute allows when it names none.</summary>
    private const string PictureExtensions = "png,jpg,jpeg,gif";

    /// <summary>The characters a phone number may hold beside digits and white space.</summary>
    private const string PhoneMarks = "-.()";

    /// <summary>The characters Base64 writes values with, each at its value's place.</summary>
    private const string Base64Values = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/";

    /// <summary>The number of characters Base64 writes a group in.</summary>
    private const int Base64Group = 4;

    /// <summary>The most padding a Base64 text ends with.</summary>
    private const int MostPadding = 2;

    /// <summary>The base of a card number's digits.</summary>
    private const int Ten = 10;

    /// <summary>Gets whether a text is an address a URL attribute takes.</summary>
    /// <param name="text">The text.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    internal static bool IsUrl(string text) =>
        text.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
        || text.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
        || text.StartsWith("ftp://", StringComparison.OrdinalIgnoreCase);

    /// <summary>Gets whether a text is an email address: one at sign, with something on each side, on one line.</summary>
    /// <param name="text">The text.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    internal static bool IsEmail(string text)
    {
        if (text.IndexOf('\r') >= 0 || text.IndexOf('\n') >= 0)
        {
            return false;
        }

        var at = text.IndexOf('@');
        return at > 0 && at != text.Length - 1 && at == text.LastIndexOf('@');
    }

    /// <summary>Gets whether a text is a phone number, with any extension after it.</summary>
    /// <param name="text">The text.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    internal static bool IsPhone(string text)
    {
        var number = WithoutExtension(text.Replace("+", string.Empty).TrimEnd());
        var digits = false;
        foreach (var character in number)
        {
            digits |= char.IsDigit(character);
            if (!char.IsDigit(character) && !char.IsWhiteSpace(character) && PhoneMarks.IndexOf(character) < 0)
            {
                return false;
            }
        }

        return digits;
    }

    /// <summary>Gets whether a text is a card number: digits, spaces and hyphens whose digits pass the Luhn check.</summary>
    /// <param name="text">The text.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    internal static bool IsCreditCard(string text)
    {
        var sum = 0;
        var doubled = false;
        for (var i = text.Length - 1; i >= 0; i--)
        {
            var character = text[i];
            if (character is '-' or ' ')
            {
                continue;
            }

            if (character is < '0' or > '9')
            {
                return false;
            }

            var digit = (character - '0') * (doubled ? 1 + 1 : 1);
            doubled = !doubled;
            sum += (digit / Ten) + (digit % Ten);
        }

        return sum % Ten == 0;
    }

    /// <summary>Gets whether a text is Base64, with white space allowed anywhere.</summary>
    /// <param name="text">The text.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    internal static bool IsBase64(string text)
    {
        var written = string.Concat(text.Split(' ', '\t', '\r', '\n'));
        var data = written.TrimEnd('=');
        var padding = written.Length - data.Length;
        if (padding > MostPadding || written.Length % Base64Group != 0)
        {
            return false;
        }

        var last = 0;
        foreach (var character in data)
        {
            last = Base64Values.IndexOf(character);
            if (last < 0)
            {
                return false;
            }
        }

        // The bits of the last character that padding leaves over must be zero.
        return last % (1 << (padding + padding)) == 0;
    }

    /// <summary>Gets the extensions an attribute allows, each with its dot.</summary>
    /// <param name="written">The attribute's list, or <see langword="null"/> for the usual pictures.</param>
    /// <returns>The extensions, in lower case.</returns>
    internal static string[] Extensions(string? written)
    {
        var list = string.IsNullOrWhiteSpace(written) ? PictureExtensions : written!;
        var parts = list.Replace(" ", string.Empty).Replace(".", string.Empty).ToLowerInvariant().Split(',');
        for (var i = 0; i < parts.Length; i++)
        {
            parts[i] = $".{parts[i]}";
        }

        return parts;
    }

    /// <summary>Gets whether a file name ends in one of some extensions.</summary>
    /// <param name="path">The file name.</param>
    /// <param name="extensions">The extensions.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    internal static bool HasExtension(string path, string[] extensions) =>
        Array.IndexOf(extensions, Path.GetExtension(path).ToLowerInvariant()) >= 0;

    /// <summary>Takes an extension such as "ext. 12" or "x12" off the end of a phone number.</summary>
    /// <param name="number">The number.</param>
    /// <returns>The number without it.</returns>
    private static string WithoutExtension(string number)
    {
        foreach (var mark in new[] { "ext.", "ext", "x" })
        {
            var at = number.LastIndexOf(mark, StringComparison.OrdinalIgnoreCase);
            if (at >= 0 && IsExtensionNumber(number.Remove(0, at + mark.Length)))
            {
                return number.Remove(at);
            }
        }

        return number;
    }

    /// <summary>Gets whether a text is the digits of an extension.</summary>
    /// <param name="text">The text.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    private static bool IsExtensionNumber(string text)
    {
        var digits = text.TrimStart();
        foreach (var character in digits)
        {
            if (!char.IsDigit(character))
            {
                return false;
            }
        }

        return digits.Length > 0;
    }
}
