// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Runtime.CompilerServices;
using System.Text;

namespace HyperPresentation.Icons;

/// <summary>
/// Writes an app's desktop entry as the freedesktop Desktop Entry Specification has it
/// (<see href="https://specifications.freedesktop.org/desktop-entry/latest/"/>). The file is named for the app's id, which is what a
/// Wayland compositor matches a window's app id against to find its name and icon. <c>StartupWMClass</c> names the same id, which is what
/// an X11 window's <c>WM_CLASS</c> holds.
/// </summary>
public static class DesktopEntry
{
    /// <summary>The characters of an app id, which is a reverse domain name.</summary>
    private static readonly SearchValues<char> IdCharacters = SearchValues.Create("-._0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz");

    /// <summary>The characters that make an argument of the Exec key need quotes.</summary>
    private static readonly SearchValues<char> Reserved = SearchValues.Create(" \t\n\"'\\><~|&;$*?#()`");

    /// <summary>Refuses an app id that cannot name a file.</summary>
    /// <param name="applicationId">The app's id.</param>
    /// <exception cref="ArgumentException">It is empty, starts with a full stop or holds another character than letters, digits, <c>-</c>, <c>.</c> and <c>_</c>.</exception>
    public static void RequireApplicationId(string applicationId)
    {
        ArgumentException.ThrowIfNullOrEmpty(applicationId);
        if (applicationId[0] == '.' || applicationId.AsSpan().ContainsAnyExcept(IdCharacters))
        {
            throw new ArgumentException($"\"{applicationId}\" is not an application id: use letters, digits, '-', '.' and '_'.", nameof(applicationId));
        }
    }

    /// <summary>Writes the entry of an app.</summary>
    /// <param name="applicationId">The app's id.</param>
    /// <param name="name">The name people see.</param>
    /// <param name="program">The program to start: a name on the path or a full path.</param>
    /// <returns>The file's text.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string Write(string applicationId, string name, string program) => Write(applicationId, name, program, string.Empty);

    /// <summary>Writes the entry of an app whose program is given what was opened.</summary>
    /// <param name="applicationId">The app's id.</param>
    /// <param name="name">The name people see.</param>
    /// <param name="program">The program to start: a name on the path or a full path.</param>
    /// <param name="fieldCode">The field code after the program, such as <c>%U</c>, or empty.</param>
    /// <returns>The file's text.</returns>
    public static string Write(string applicationId, string name, string program, string fieldCode)
    {
        ArgumentNullException.ThrowIfNull(fieldCode);
        RequireApplicationId(applicationId);
        ArgumentException.ThrowIfNullOrEmpty(name);
        ArgumentException.ThrowIfNullOrEmpty(program);
        var command = fieldCode.Length > 0 ? $"{Quote(program)} {fieldCode}" : Quote(program);
        return $"[Desktop Entry]\nType=Application\nName={Escape(name)}\nExec={Escape(command)}\nIcon={applicationId}\nTerminal=false\nStartupWMClass={applicationId}\n";
    }

    /// <summary>Writes a value with the escapes of a string value.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The escaped value.</returns>
    /// <exception cref="NullReferenceException">The value is null.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string Escape(string value) =>
        value.Replace("\\", @"\\", StringComparison.Ordinal)
            .Replace("\n", @"\n", StringComparison.Ordinal)
            .Replace("\r", @"\r", StringComparison.Ordinal)
            .Replace("\t", @"\t", StringComparison.Ordinal);

    /// <summary>Quotes an argument of the Exec key, where a percent sign is written twice.</summary>
    /// <param name="argument">The argument.</param>
    /// <returns>The argument as the key holds it, before the escapes of a string.</returns>
    private static string Quote(string argument)
    {
        var doubled = argument.Replace("%", "%%", StringComparison.Ordinal);
        if (!doubled.AsSpan().ContainsAny(Reserved))
        {
            return doubled;
        }

        var quoted = new StringBuilder().Append('"');
        foreach (var character in doubled)
        {
            if (character is '"' or '`' or '$' or '\\')
            {
                _ = quoted.Append('\\');
            }

            _ = quoted.Append(character);
        }

        return quoted.Append('"').ToString();
    }
}
