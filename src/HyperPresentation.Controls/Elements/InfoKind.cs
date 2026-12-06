// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>What a notice tells: its tone, which sets its colour and its mark.</summary>
public enum InfoKind
{
    /// <summary>Plain information.</summary>
    Information = 0,

    /// <summary>Something went well.</summary>
    Success = 1,

    /// <summary>Something needs attention.</summary>
    Warning = 2,

    /// <summary>Something went wrong.</summary>
    Error = 3,
}
