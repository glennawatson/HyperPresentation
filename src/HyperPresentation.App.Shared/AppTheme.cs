// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.App.Description;

/// <summary>What an app changes about one built-in theme.</summary>
[DebuggerDisplay("AppTheme: {Kind}")]
public sealed record AppTheme
{
    /// <summary>Gets or sets the theme's name, such as <c>light</c>.</summary>
    public string Kind { get; init; } = string.Empty;

    /// <summary>Gets or sets the accent as 0xAARRGGBB, or <see langword="null"/> for the theme's.</summary>
    public uint? Accent { get; init; }

    /// <summary>Gets or sets the surfaces whose colours change.</summary>
    public AppSurface[] Surfaces { get; init; } = [];

    /// <summary>Gets or sets the colours of icons by tone.</summary>
    public AppTone[] Tones { get; init; } = [];

    /// <summary>Gets or sets the styles elements can name.</summary>
    public AppStyle[] Styles { get; init; } = [];
}
