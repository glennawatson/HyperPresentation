// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Windows;

/// <summary>The buttons a message box offers. Each system writes them in its own language and orders them its own way.</summary>
public enum MessageButtons
{
    /// <summary>OK alone.</summary>
    Ok = 0,

    /// <summary>OK and Cancel.</summary>
    OkCancel = 1,

    /// <summary>Yes and No.</summary>
    YesNo = 2,

    /// <summary>Yes, No and Cancel.</summary>
    YesNoCancel = 3,
}
