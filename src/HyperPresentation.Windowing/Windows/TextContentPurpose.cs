// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Windows;

/// <summary>What the text of a focused control is for, so an input method can offer the right layout. The values are those of the Wayland protocol.</summary>
public enum TextContentPurpose
{
    /// <summary>Ordinary text.</summary>
    Normal = 0,

    /// <summary>Letters only.</summary>
    Alpha = 1,

    /// <summary>Digits only.</summary>
    Digits = 2,

    /// <summary>A number, with a sign and a decimal separator.</summary>
    Number = 3,

    /// <summary>A telephone number.</summary>
    Phone = 4,

    /// <summary>A web address.</summary>
    Url = 5,

    /// <summary>An email address.</summary>
    Email = 6,

    /// <summary>A person's name.</summary>
    Name = 7,

    /// <summary>A password.</summary>
    Password = 8,

    /// <summary>A numeric password.</summary>
    Pin = 9,

    /// <summary>A date.</summary>
    Date = 10,

    /// <summary>A time of day.</summary>
    Time = 11,

    /// <summary>A date and time.</summary>
    DateTime = 12,

    /// <summary>Input to a terminal.</summary>
    Terminal = 13,
}
