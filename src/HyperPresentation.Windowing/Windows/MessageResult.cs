// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Windows;

/// <summary>The button the user chose in a message box. Closing it without choosing counts as Cancel, or No where there is no Cancel.</summary>
public enum MessageResult
{
    /// <summary>The user chose OK.</summary>
    Ok = 0,

    /// <summary>The user chose Cancel, or closed the box.</summary>
    Cancel = 1,

    /// <summary>The user chose Yes.</summary>
    Yes = 2,

    /// <summary>The user chose No.</summary>
    No = 3,
}
