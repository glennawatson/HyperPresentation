// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>How a run of a <see cref="RichLabel"/>'s text is shown.</summary>
internal enum RichRunKind
{
    /// <summary>Plain text.</summary>
    Plain = 0,

    /// <summary>Strong text, from <c>**text**</c>.</summary>
    Strong = 1,

    /// <summary>Code in the fixed-width face, from <c>`text`</c>.</summary>
    Code = 2,

    /// <summary>A link, from <c>[text](target)</c>.</summary>
    Link = 3,
}
