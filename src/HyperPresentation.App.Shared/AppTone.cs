// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.App.Description;

/// <summary>The colour an app gives icons of one tone.</summary>
/// <param name="Name">The tone, a name the app chose.</param>
/// <param name="Argb">The colour as 0xAARRGGBB.</param>
[DebuggerDisplay("AppTone: {Name}")]
public sealed record AppTone(string Name, uint Argb);
