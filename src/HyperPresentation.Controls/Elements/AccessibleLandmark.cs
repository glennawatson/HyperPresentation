// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>The part of a window a panel holds, which a screen reader user can jump straight to.</summary>
public enum AccessibleLandmark
{
    /// <summary>The panel is no landmark.</summary>
    None = 0,

    /// <summary>What the window is for, such as the document.</summary>
    Main = 1,

    /// <summary>The ways to move about, such as a side bar of pages.</summary>
    Navigation = 2,

    /// <summary>Where the user searches.</summary>
    Search = 3,

    /// <summary>Fields filled in together.</summary>
    Form = 4,

    /// <summary>Any other part worth jumping to. Give it an accessible name that says which.</summary>
    Region = 5,
}
