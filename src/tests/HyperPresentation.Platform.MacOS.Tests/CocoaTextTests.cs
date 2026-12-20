// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Input;
using HyperPresentation.Platform.MacOS.Cocoa;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Platform.MacOS.Tests;

/// <summary>Which characters of a key press are text.</summary>
public sealed class CocoaTextTests
{
    /// <summary>Printing characters are text, and control characters, delete and the private function key range are not.</summary>
    /// <param name="scalar">The Unicode scalar value.</param>
    /// <param name="expected">Whether it is text.</param>
    /// <returns>A task.</returns>
    [Test]
    [Arguments(0x1F, false)]
    [Arguments(0x20, true)]
    [Arguments(0x41, true)]
    [Arguments(0x7E, true)]
    [Arguments(0x7F, false)]
    [Arguments(0xF6FF, true)]
    [Arguments(0xF700, false)]
    [Arguments(0xF8FF, false)]
    [Arguments(0xF900, true)]
    [Arguments(0x1F600, true)]
    public async Task OnlyPrintingCharactersAreText(int scalar, bool expected) => await Assert.That(CocoaText.IsText(scalar)).IsEqualTo(expected);

    /// <summary>A key press with no characters reports no text.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task NoCharactersReportNothing()
    {
        List<TypedCharacter> reported = [];
        using var typed = new Signal<TypedCharacter>();
        using (typed.Subscribe(reported.Add))
        {
            CocoaText.Report(null, KeyModifiers.None, typed);
        }

        await Assert.That(reported).IsEmpty();
    }
}
