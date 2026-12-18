// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Text;
using CsCheck;
using HyperPresentation.Platform.Linux.X11;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using Microsoft.Extensions.Logging.Abstractions;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Verifies that Xlib's resource parser never sees the resource text as another program wrote it. The parser reads past the
/// end of some text, which ends the process now and then, and reads the files its include lines name, which shows every time.
/// </summary>
public sealed partial class X11ResourceParserTests
{
    /// <summary>The root window property that holds the desktop's settings.</summary>
    private const string Resources = "RESOURCE_MANAGER";

    /// <summary>A comment line that is not ASCII and has no end of line, which Xlib's parser reads past.</summary>
    private const string Unreadable = "#é:";

    /// <summary>The dots per inch of a screen that is one and a half times the usual size.</summary>
    private const double HalfAgainDpi = 144;

    /// <summary>The longest line a test writes.</summary>
    private const int LongestLine = 300;

    /// <summary>The ways a line of a test starts.</summary>
    private static readonly string[] Starts =
        ["Xft.dpi:", "Xcursor.theme:", "Xcursor.theme_core:", "Xcursor.size:", "#include ", "#", "!", "Other.name:", string.Empty];

    /// <summary>Verifies a window opens at the desktop's scale, and Xlib answers no setting from a file the text includes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Session_DoesNotHandTheDesktopsTextToXlibsParser()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var included = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        try
        {
            await File.WriteAllTextAsync(included, "Probe.value:\tread\n");
            harness.Peer.SetRootText(Resources, $"#include \"{included}\"\nXft.dpi:\t144\nXcursor.theme:\tplain\n{Unreadable}");

            using var session = new X11Session(X11Display.Open(harness.Name), harness.Name, default, NullLogger.Instance, X11Patience.Standard, nameof(X11ResourceParserTests));
            var fromFile = Default(session.Display, "Probe\0"u8, "value\0"u8);
            var theme = Default(session.Display, "Xcursor\0"u8, "theme\0"u8);

            await Assert.That(session.Scale).IsEqualTo(DisplayScale.FromDpi(HalfAgainDpi));
            await Assert.That(fromFile).IsNull();
            await Assert.That(theme).IsEqualTo("plain");
        }
        finally
        {
            harness.Peer.RemoveRootProperty(Resources);
            File.Delete(included);
        }
    }

    /// <summary>Verifies that whatever the text holds, only short printable ASCII settings that are asked for reach Xlib.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyText_KeepsOnlyPlainSettings()
    {
        var checkedCases = 0;
        var line = Gen.Select(
            Gen.Int[0, Starts.Length - 1].Select(static index => Starts[index]),
            Gen.String[Gen.Char["ab9 \t\\#\"é\0\r:.*"], 0, LongestLine],
            static (start, rest) => start + rest);
        line.Array[0, 1 + 1 + 1 + 1].Sample(
            lines =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var safe = X11Resources.Safe(Encoding.UTF8.GetBytes(string.Join('\n', lines)));
                var kept = Encoding.UTF8.GetString(safe.AsSpan(0, safe.Length - 1)).Split('\n', StringSplitOptions.RemoveEmptyEntries);
                return safe[^1] == 0 && Array.TrueForAll(kept, IsPlain);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Gets whether a kept line is one Xlib's parser can take.</summary>
    /// <param name="line">The line.</param>
    /// <returns>True when it is.</returns>
    private static bool IsPlain(string line) =>
        (line.StartsWith("Xft.dpi:", StringComparison.Ordinal) || line.StartsWith("Xcursor.", StringComparison.Ordinal))
        && line.All(static found => found == '\t' || (found is >= ' ' and <= '~' && found != '\\'));

    /// <summary>Asks Xlib for a setting of a display.</summary>
    /// <param name="display">The display.</param>
    /// <param name="program">The program or class the setting belongs to.</param>
    /// <param name="option">The setting.</param>
    /// <returns>The setting's text, or null when Xlib has none.</returns>
    private static string? Default(nint display, ReadOnlySpan<byte> program, ReadOnlySpan<byte> option) =>
        Marshal.PtrToStringUTF8(XGetDefault(display, program, option));

    /// <summary>Native <c>XGetDefault</c>, which the cursor library calls on a window's display.</summary>
    /// <param name="display">The display.</param>
    /// <param name="program">The program or class, with a terminator.</param>
    /// <param name="option">The setting, with a terminator.</param>
    /// <returns>The address of the text, or 0.</returns>
    [LibraryImport("libX11.so.6", EntryPoint = "XGetDefault")]
    private static partial nint XGetDefault(nint display, ReadOnlySpan<byte> program, ReadOnlySpan<byte> option);
}
