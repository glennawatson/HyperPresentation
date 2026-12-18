// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Windows;

/// <summary>Whether a person asked the system for light or dark surfaces.</summary>
public enum SystemTheme
{
    /// <summary>The system does not say, or the person chose neither.</summary>
    Unknown = 0,

    /// <summary>Light surfaces.</summary>
    Light = 1,

    /// <summary>Dark surfaces.</summary>
    Dark = 2,
}
