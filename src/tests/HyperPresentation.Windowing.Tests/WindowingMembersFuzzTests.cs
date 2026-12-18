// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Calls the windowing helpers that read the process's settings with generated input.</summary>
public sealed class WindowingMembersFuzzTests
{
    /// <summary>The smallest scale a window takes.</summary>
    private const double Smallest = 0.5;

    /// <summary>The largest scale a window takes.</summary>
    private const double Largest = 8;

    /// <summary>The longest word of a menu.</summary>
    private const int LongestWord = 32;

    /// <summary>The setting that overrides the render backend.</summary>
    private const string BackendVariable = "HYPERPRESENTATION_RENDER_BACKEND";

    /// <summary>Verifies that any detected scale is resolved with the process's override and kept in range.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDetectedScale_IsResolvedWithTheProcessSetting()
    {
        var checkedCases = 0;
        Gen.Double.Sample(
            detected =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var resolved = DisplayScale.Resolve(detected);
                var setting = Environment.GetEnvironmentVariable(DisplayScale.OverrideVariable);
                return resolved is >= Smallest and <= Largest && BitConverter.DoubleToInt64Bits(resolved) == BitConverter.DoubleToInt64Bits(DisplayScale.Resolve(detected, setting));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that any chosen backend gives way only to a setting that names one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyChosenBackend_GivesWayOnlyToTheSetting()
    {
        var checkedCases = 0;
        Gen.Enum<RenderBackendPreference>().Sample(
            chosen =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var asked = RenderBackendChoices.Parse(Environment.GetEnvironmentVariable(BackendVariable));
                return RenderBackendChoices.Choose(chosen) == (asked ?? chosen);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that this process is accepted only when it is a 64-bit one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyProcessWidth_IsAcceptedOnlyWhenSixtyFourBit()
    {
        var checkedCases = 0;
        Gen.Bool.Sample(
            sixtyFourBit =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return Accepts(static () => SixtyFourBitProcess.Require()) == Environment.Is64BitProcess
                    && Accepts(() => SixtyFourBitProcess.Require(sixtyFourBit)) == sixtyFourBit;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that any words of the application menu are read back in their own places.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyMenuWords_AreReadBack()
    {
        var checkedCases = 0;
        var word = Gen.String[0, LongestWord];
        Gen.Select(word, word, word, word).Sample(
            (hide, others, showAll, quit) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var menu = new NativeAppMenu(hide, others, showAll, quit);
                return FieldValues.All(menu.Hide == hide, menu.HideOthers == others, menu.ShowAll == showAll, menu.Quit == quit);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Tells whether a requirement passes.</summary>
    /// <param name="requirement">The requirement.</param>
    /// <returns>Whether it did not throw.</returns>
    private static bool Accepts(Action requirement)
    {
        try
        {
            requirement();
            return true;
        }
        catch (PlatformNotSupportedException)
        {
            return false;
        }
    }
}
