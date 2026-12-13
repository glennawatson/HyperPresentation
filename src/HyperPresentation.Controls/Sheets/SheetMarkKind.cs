// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Sheets;

/// <summary>How a mark over a sheet is drawn.</summary>
public enum SheetMarkKind
{
    /// <summary>A soft fill in the selection colour, such as every match of a search.</summary>
    Found = 0,

    /// <summary>A strong fill in the selection colour with a focus edge, such as the match in hand or the word being read aloud.</summary>
    Current = 1,

    /// <summary>A focus edge with no fill, such as a chosen area.</summary>
    Outline = 2,
}
