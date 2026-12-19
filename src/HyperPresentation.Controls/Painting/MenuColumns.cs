// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Painting;

/// <summary>
/// The columns a menu keeps before its labels. A menu has only the columns one of its rows uses, so labels line up and no menu has
/// an empty gutter.
/// </summary>
[Flags]
public enum MenuColumns
{
    /// <summary>The labels start at the edge.</summary>
    None = 0,

    /// <summary>Icons and glyphs. With no column for checks, a ticked row shows its tick here instead.</summary>
    Icons = 1 << 0,

    /// <summary>Check boxes and radio buttons, which show an option that is off as well as one that is on.</summary>
    Checks = 1 << 1,
}
