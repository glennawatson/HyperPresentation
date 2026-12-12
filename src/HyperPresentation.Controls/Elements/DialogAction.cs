// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>What a button does to the dialog it is in when clicked.</summary>
public enum DialogAction
{
    /// <summary>Nothing; the button only signals its click.</summary>
    None = 0,

    /// <summary>Closes the dialog and marks it accepted.</summary>
    Accept = 1,

    /// <summary>Closes the dialog without accepting it.</summary>
    Cancel = 2,
}
