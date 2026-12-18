// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using HyperPresentation.Platform.Linux.X11;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Reads window properties through Xlib.</summary>
public sealed class X11PropertyTests
{
    /// <summary>The bits of one element of a text property.</summary>
    private const int ByteFormat = 8;

    /// <summary>The bits of one element of a list of numbers.</summary>
    private const int LongFormat = 32;

    /// <summary>How much of a property to read, in 32-bit units.</summary>
    private const nint ReadUnits = 1024;

    /// <summary>The window number X11 reserves for no window, which every request for a window refuses.</summary>
    private const nint NoWindow = 0;

    /// <summary>The numbers written to a property.</summary>
    private static readonly long[] Numbers = [3, 5, 8];

    /// <summary>Verifies a text property is read as its bytes, and a list of numbers as one C long each.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Read_GivesTheValueInItsFormat()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var peer = harness.Peer;
        peer.SetRootText("HYPERPRESENTATION_TEXT", "hello");
        peer.SetOwnAtoms("HYPERPRESENTATION_NUMBERS", Numbers);

        var text = X11Property.Read(peer.Display, peer.Root, peer.Atom("HYPERPRESENTATION_TEXT"), ReadUnits, true, 0);
        var numbers = X11Property.Read(peer.Display, peer.Window, peer.Atom("HYPERPRESENTATION_NUMBERS"), ReadUnits, false, 0);

        await Assert.That(text!.Value.Format).IsEqualTo(ByteFormat);
        await Assert.That(Encoding.UTF8.GetString(text.Value.Data)).IsEqualTo("hello");
        await Assert.That(numbers!.Value.Format).IsEqualTo(LongFormat);
        await Assert.That(numbers.Value.Longs.ToArray().Select(static value => (long)value)).IsEquivalentTo(Numbers);
    }

    /// <summary>Verifies a property a window does not have, and a window that does not exist, give no value.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Read_MissingPropertyOrWindow_GivesNothing()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var peer = harness.Peer;
        var property = peer.Atom("HYPERPRESENTATION_NEVER_SET");

        var missingProperty = X11Property.Read(peer.Display, peer.Window, property, ReadUnits, false, 0);
        var missingWindow = X11Property.Read(peer.Display, NoWindow, property, ReadUnits, false, 0);

        await Assert.That(missingProperty).IsNull();
        await Assert.That(missingWindow).IsNull();
    }

    /// <summary>Verifies a read gives a value only when the request succeeded and returned an address, which a failed request may leave unset.</summary>
    /// <param name="read">What the read returned.</param>
    /// <param name="data">The address it gave.</param>
    /// <param name="expected">Whether there is a value.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0, 8, true)]
    [Arguments(0, 0, false)]
    [Arguments(1, 8, false)]
    [Arguments(1, 0, false)]
    public async Task Succeeded_NeedsSuccessAndAnAddress(int read, int data, bool expected) =>
        await Assert.That(X11Property.Succeeded(read, data)).IsEqualTo(expected);
}
