// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Core.Tests;

/// <summary>Checks the reading of a system's table of key codes.</summary>
public sealed class KeyCodesTests
{
    /// <summary>Verifies names and hexadecimal codes are read across spaces and lines.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Read_TakesEachEntry()
    {
        var keys = KeyCodes.Read("Left=25  Right=FF53\r\n Enter=0D");

        await Assert.That(keys.Count).IsEqualTo(1 + 1 + 1);
        await Assert.That(keys[0x25]).IsEqualTo(Key.Left);
        await Assert.That(keys[0xFF53]).IsEqualTo(Key.Right);
        await Assert.That(keys[0x0D]).IsEqualTo(Key.Enter);
    }

    /// <summary>Verifies a wrong entry is refused.</summary>
    /// <param name="table">The table.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("Left")]
    [Arguments("Left=zz")]
    public async Task Read_RefusesAnEntryWithoutACode(string table) => await Assert.That(() => KeyCodes.Read(table)).Throws<FormatException>();

    /// <summary>Verifies an unknown name and a code written twice are refused.</summary>
    /// <param name="table">The table.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("Nothing=1")]
    [Arguments("Left=1 Right=1")]
    public async Task Read_RefusesAWrongName(string table) => await Assert.That(() => KeyCodes.Read(table)).Throws<ArgumentException>();

    /// <summary>Verifies any table written from keys and codes reads back.</summary>
    [Test]
    public void Read_RoundTrips() =>
        Gen.Dictionary(Gen.UInt, Gen.Enum<Key>())[0, 20].Sample(static map =>
        {
            var table = string.Join(' ', map.Select(static pair => $"{pair.Value}={pair.Key:X}"));
            var read = KeyCodes.Read(table);
            return read.Count == map.Count && map.All(pair => read[pair.Key].ToString() == pair.Value.ToString());
        });
}
