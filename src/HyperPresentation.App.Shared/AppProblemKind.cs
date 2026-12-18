// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.App.Description;

/// <summary>The ways <c>app.ui.json</c> can be wrong.</summary>
public enum AppProblemKind
{
    /// <summary>The text is not JSON.</summary>
    NotJson = 0,

    /// <summary>A member has a name nothing reads.</summary>
    UnknownMember = 1,

    /// <summary>A value is of the wrong kind, or a member is written twice.</summary>
    WrongShape = 2,

    /// <summary>A member that must be there is not.</summary>
    Missing = 3,

    /// <summary>A value is not one the systems accept.</summary>
    BadValue = 4,

    /// <summary>A list names one thing twice.</summary>
    Duplicate = 5,

    /// <summary>Two settings cannot both hold.</summary>
    Contradiction = 6,

    /// <summary>A setting does nothing.</summary>
    NoEffect = 7,
}
