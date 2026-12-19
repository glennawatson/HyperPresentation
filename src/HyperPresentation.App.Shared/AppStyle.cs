// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.App.Description;

/// <summary>A style elements can name.</summary>
/// <param name="Name">The name, which the app chose.</param>
/// <param name="Background">The background as 0xAARRGGBB, or <see langword="null"/> for the theme's.</param>
/// <param name="Foreground">The text as 0xAARRGGBB, or <see langword="null"/> for the theme's.</param>
/// <param name="Accent">The accent as 0xAARRGGBB, or <see langword="null"/> for the theme's.</param>
/// <param name="Radius">The corner radius, or <see langword="null"/> for the theme's.</param>
[DebuggerDisplay("AppStyle: {Name}")]
public sealed record AppStyle(string Name, uint? Background, uint? Foreground, uint? Accent, int? Radius);
