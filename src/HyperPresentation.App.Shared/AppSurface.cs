// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.App.Description;

/// <summary>The colours an app gives one kind of surface.</summary>
/// <param name="Name">The surface, such as <c>window</c>.</param>
/// <param name="Background">The background as 0xAARRGGBB, or <see langword="null"/> for the theme's.</param>
/// <param name="Foreground">The text as 0xAARRGGBB, or <see langword="null"/> for the theme's.</param>
[DebuggerDisplay("AppSurface: {Name}")]
public sealed record AppSurface(string Name, uint? Background, uint? Foreground);
