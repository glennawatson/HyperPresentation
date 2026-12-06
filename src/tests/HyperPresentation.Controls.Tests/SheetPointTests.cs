// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Sheets;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the sheet point and place records.</summary>
public sealed class SheetPointTests
{
    /// <summary>The place's scale.</summary>
    private const float Scale = 2;

    /// <summary>The place's left edge.</summary>
    private const double Left = 10;

    /// <summary>The place's top edge.</summary>
    private const double Top = 20;

    /// <summary>A point's offset within the sheet.</summary>
    private const double Offset = 3;

    /// <summary>Verifies that a point is on a sheet when its sheet is not negative.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsOnSheet_IsTrueFromSheetZero()
    {
        await Assert.That(new SheetPoint(0, 0, 0).IsOnSheet).IsTrue();
        await Assert.That(new SheetPoint(-1, 0, 0).IsOnSheet).IsFalse();
    }

    /// <summary>Verifies that a place maps a point of the sheet to the window by its origin and scale.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ToWindow_ScalesAndOffsetsByThePlace()
    {
        var place = new SheetPlace(1, new LayoutRect(Left, Top, Left, Left), Scale);

        var mapped = place.ToWindow(Offset, Offset);

        await Assert.That(mapped.X).IsEqualTo(Left + (Offset * Scale));
        await Assert.That(mapped.Y).IsEqualTo(Top + (Offset * Scale));
    }
}
