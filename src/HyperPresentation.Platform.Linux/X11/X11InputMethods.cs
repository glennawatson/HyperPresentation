// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Text;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>Opens the input method and reports what it lacks.</summary>
internal static class X11InputMethods
{
    /// <summary>The LC_CTYPE category of setlocale.</summary>
    private const int LocaleCharacterType = 0;

    /// <summary>The first character that is text rather than a control code.</summary>
    private const int FirstPrinting = 0x20;

    /// <summary>The delete control code.</summary>
    private const int Delete = 0x7F;

    /// <summary>Publishes each character of committed UTF-8 text, leaving out control codes.</summary>
    /// <param name="utf8">The text.</param>
    /// <param name="x">The pointer's left.</param>
    /// <param name="y">The pointer's top.</param>
    /// <param name="modifiers">The modifiers held.</param>
    /// <param name="events">Receives the events.</param>
    internal static void Report(ReadOnlySpan<byte> utf8, int x, int y, uint modifiers, IObserver<WindowEvent> events)
    {
        while (!utf8.IsEmpty)
        {
            _ = Rune.DecodeFromUtf8(utf8, out var rune, out var consumed);
            utf8 = utf8[consumed..];
            if (rune.Value >= FirstPrinting && rune.Value != Delete)
            {
                events.OnNext(new(WindowEventKind.TextInput, x, y, (uint)rune.Value, modifiers));
            }
        }
    }

    /// <summary>Opens the input method of a display with the locale of the environment.</summary>
    /// <param name="display">The display.</param>
    /// <returns>The method, or 0 when there is none.</returns>
    [ExcludeFromCodeCoverage(Justification = "No test machine has a locale Xlib refuses, or a display without Xlib's built-in input method.")]
    internal static nint OpenMethod(nint display)
    {
        if (NativeMethods.SetLocale(LocaleCharacterType, "\0"u8) == 0 || NativeMethods.XSupportsLocale() == 0)
        {
            return 0;
        }

        _ = NativeMethods.XSetLocaleModifiers("\0"u8);
        return NativeMethods.XOpenIM(display, 0, 0, 0);
    }
}
