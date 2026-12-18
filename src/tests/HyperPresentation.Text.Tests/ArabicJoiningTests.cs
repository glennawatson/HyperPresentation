// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Checks how characters of the cursive scripts join their neighbours, and which form each letter of a run takes.</summary>
public sealed class ArabicJoiningTests
{
    /// <summary>Verifies the joining type of a character.</summary>
    /// <param name="codePoint">The code point.</param>
    /// <param name="type">The joining type's name.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0x0640, "Causing")]
    [Arguments(0x200D, "Causing")]
    [Arguments(0x200C, "None")]
    [Arguments(0x180E, "None")]
    [Arguments(0x0628, "Dual")]
    [Arguments(0x0627, "Right")]
    [Arguments(0x06D5, "Right")]
    [Arguments(0x0621, "None")]
    [Arguments(0x06E5, "None")]
    [Arguments(0x0660, "None")]
    [Arguments(0x0300, "Transparent")]
    [Arguments(0x064B, "Transparent")]
    [Arguments(0x0600, "Transparent")]
    [Arguments(0x1820, "Dual")]
    [Arguments(0x1807, "Dual")]
    [Arguments(0x1887, "Dual")]
    [Arguments(0x18AA, "Dual")]
    [Arguments(0x180A, "Causing")]
    [Arguments(0x1800, "None")]
    [Arguments(0x1880, "None")]
    [Arguments(0x18AB, "None")]
    [Arguments(0x1808, "None")]
    [Arguments(0x1878, "Dual")]
    [Arguments(0x18A8, "Dual")]
    [Arguments(0x0750, "Dual")]
    [Arguments(0x0759, "Right")]
    [Arguments(0x0041, "None")]
    public async Task TypeOf_ClassifiesCharacters(int codePoint, string type) =>
        await Assert.That(ArabicJoining.TypeOf(codePoint)).IsEqualTo(Enum.Parse<JoiningType>(type));

    /// <summary>Verifies the form each character of a run takes. The forms are: 0 none, i isolated, f final, m medial, n initial.</summary>
    /// <param name="codePoints">The code points in hexadecimal.</param>
    /// <param name="forms">The expected forms, one letter for each character.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("0628 0628 0628", "nmf")]
    [Arguments("0627 0628", "ii")]
    [Arguments("0628 0627", "nf")]
    [Arguments("0628 064B 0628", "n0f")]
    [Arguments("0628 0640 0628", "nmf")]
    [Arguments("0628 200C 0628", "i0i")]
    [Arguments("0041", "0")]
    [Arguments("0628", "i")]
    [Arguments("0041 0628 0041", "0i0")]
    [Arguments("1820 1820", "nf")]
    [Arguments("064B 0628", "0i")]
    public async Task AssignForms_PicksTheForm(string codePoints, string forms)
    {
        int[] points = [.. codePoints.Split(' ').Select(static hex => int.Parse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture))];
        var masks = new uint[points.Length];

        ArabicJoining.AssignForms(points, masks);

        await Assert.That(string.Concat(masks.Select(Letter))).IsEqualTo(forms);
    }

    /// <summary>Names a form mask.</summary>
    /// <param name="mask">The mask.</param>
    /// <returns>The form's letter.</returns>
    private static char Letter(uint mask) => mask switch
    {
        _ when mask == ShapeMasks.Isolated => 'i',
        _ when mask == ShapeMasks.Final => 'f',
        _ when mask == ShapeMasks.Medial => 'm',
        _ when mask == ShapeMasks.Initial => 'n',
        _ => '0',
    };
}
