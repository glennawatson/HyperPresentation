// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Painting;

/// <summary>The kinds of plain text a window shows.</summary>
public enum LabelKind
{
    /// <summary>Regular text.</summary>
    Body = 0,

    /// <summary>A heading over a group of controls, in strong text.</summary>
    Heading = 1,

    /// <summary>A hint or secondary detail, in the inactive text colour.</summary>
    Hint = 2,

    /// <summary>The title of a page or window, larger than a heading.</summary>
    Title = 3,

    /// <summary>A problem to put right, such as beside a field, in the colour of errors.</summary>
    Error = 4,
}
