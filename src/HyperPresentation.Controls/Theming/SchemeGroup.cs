// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Theming;

/// <summary>The groups of a KDE colour scheme file the reader keeps. A colour set's value less one is its row in the reader's table.</summary>
internal enum SchemeGroup
{
    /// <summary>A group the reader skips.</summary>
    None = 0,

    /// <summary>The window colours.</summary>
    Window = 1,

    /// <summary>The button colours.</summary>
    Button = 2,

    /// <summary>The view colours.</summary>
    View = 3,

    /// <summary>The selection colours.</summary>
    Selection = 4,

    /// <summary>The tool tip colours.</summary>
    Tooltip = 5,

    /// <summary>The header colours.</summary>
    Header = 6,

    /// <summary>The complementary colours.</summary>
    Complementary = 7,

    /// <summary>The general group, which names the scheme.</summary>
    General = 8,
}
