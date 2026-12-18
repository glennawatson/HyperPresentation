// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>When a scrolled element shows its scroll bar.</summary>
public enum ScrollBarVisibility
{
    /// <summary>The bar shows only while the content is larger than the element.</summary>
    Auto = 0,

    /// <summary>The bar always shows, even when all the content fits, so the element's size does not seem to change.</summary>
    Always = 1,

    /// <summary>The bar never shows; the wheel and the keyboard still scroll.</summary>
    Hidden = 2,
}
