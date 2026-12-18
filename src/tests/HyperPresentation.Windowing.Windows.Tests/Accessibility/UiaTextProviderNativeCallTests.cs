// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using CsCheck;
using HyperPresentation.Platform.Windows.Accessibility.Uia;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>
/// Calls the text pattern through its COM table as UI Automation does. Win64 passes a sixteen byte structure by reference, so a managed
/// signature that takes two doubles instead reads the wrong registers. These run only on Windows.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class UiaTextProviderNativeCallTests
{
    /// <summary>The place of <c>RangeFromPoint</c> in the table, after the three <c>IUnknown</c> methods and three of the pattern's own.</summary>
    private const int RangeFromPointSlot = 6;

    /// <summary>Verifies that a point passed as <c>UiAutomationCore.idl</c> declares it gives a range back.</summary>
    [Test]
    public void RangeFromPoint_TakesAPointStructure()
    {
        using var tree = new ScriptedUiaTree();
        var provider = new UiaElements(tree).Get(ScriptedUiaTree.EditId).GetPatternProvider((int)UiaPatternId.Text);

        try
        {
            Gen.Select(Gen.Double, Gen.Double).Sample((x, y) => Ask(provider, new(x, y)), threads: 1);
        }
        finally
        {
            _ = Marshal.Release(provider);
        }
    }

    /// <summary>Verifies that a point is laid out as two doubles, the horizontal one first, whatever their values.</summary>
    [Test]
    public void Point_IsTheHorizontalThenTheVerticalDouble() =>
        Gen.Select(Gen.Long, Gen.Long).Sample(static (x, y) => Bits(BitConverter.Int64BitsToDouble(x), BitConverter.Int64BitsToDouble(y)) is [var first, var second] && first == x && second == y);

    /// <summary>Reads a point's memory as whole numbers.</summary>
    /// <param name="x">The horizontal value.</param>
    /// <param name="y">The vertical value.</param>
    /// <returns>The bits, in memory order.</returns>
    private static long[] Bits(double x, double y)
    {
        var point = new UiaPoint(x, y);
        return MemoryMarshal.Cast<UiaPoint, long>([point]).ToArray();
    }

    /// <summary>Asks for the range at a point and releases it.</summary>
    /// <param name="provider">The text pattern's COM pointer.</param>
    /// <param name="point">The point.</param>
    /// <returns><see langword="true"/> when the call succeeded and gave a range.</returns>
    private static unsafe bool Ask(nint provider, UiaPoint point)
    {
        var table = *(nint**)provider;
        var rangeFromPoint = (delegate* unmanaged<nint, UiaPoint, nint*, int>)table[RangeFromPointSlot];
        var range = stackalloc nint[1];
        range[0] = 0;

        if (rangeFromPoint(provider, point, range) < 0 || range[0] == 0)
        {
            return false;
        }

        _ = Marshal.Release(range[0]);
        return true;
    }
}
