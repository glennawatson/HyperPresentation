// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Generator;

/// <summary>What a member a control declares is.</summary>
internal enum ControlMemberKind
{
    /// <summary>A value a layout sets or binds.</summary>
    Property = 0,

    /// <summary>A dependency the control is given.</summary>
    Service = 1,

    /// <summary>A signal the control raises.</summary>
    Signal = 2,
}
