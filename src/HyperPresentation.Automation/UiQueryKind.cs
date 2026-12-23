// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Automation;

/// <summary>What a <see cref="UiQuery"/> looks at to find elements.</summary>
public enum UiQueryKind
{
    /// <summary>Nothing; the query finds no element.</summary>
    None = 0,

    /// <summary>What the element is, such as a button, and optionally its name.</summary>
    Role = 1,

    /// <summary>The words the element itself shows.</summary>
    Text = 2,

    /// <summary>The words of the label that names the element.</summary>
    Label = 3,

    /// <summary>The name code gave the element.</summary>
    Identifier = 4,
}
