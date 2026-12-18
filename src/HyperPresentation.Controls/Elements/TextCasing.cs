// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>The letter case a text field gives the characters put into it. The invariant culture decides what each letter becomes.</summary>
public enum TextCasing
{
    /// <summary>Characters are kept as typed.</summary>
    None = 0,

    /// <summary>Letters become capitals.</summary>
    Upper = 1,

    /// <summary>Letters become small letters.</summary>
    Lower = 2,
}
