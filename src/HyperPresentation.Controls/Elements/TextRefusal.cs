// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>Why a text field did not take all of an edit.</summary>
[Flags]
public enum TextRefusal
{
    /// <summary>Nothing was refused.</summary>
    None = 0,

    /// <summary>A character was not one the field's rules allow.</summary>
    Character = 1 << 0,

    /// <summary>The text would have been longer than the field's limit.</summary>
    Length = 1 << 1,

    /// <summary>The field's <see cref="TextEditHandler"/> refused the edit.</summary>
    Handler = 1 << 2,
}
