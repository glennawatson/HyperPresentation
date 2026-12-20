// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Generator;

/// <summary>What a marked class's own code declares or calls, so the generator writes only private members the class uses.</summary>
/// <param name="Release">Whether the class declares a <c>Release</c> method, which disposing calls.</param>
/// <param name="SetPaint">Whether the class calls <c>SetPaint</c>.</param>
/// <param name="SetLayout">Whether the class calls <c>SetLayout</c>.</param>
/// <param name="SetValue">Whether the class calls <c>SetValue</c>.</param>
/// <param name="Observes">Whether the class declares observables for the build to write, which disposing completes.</param>
/// <param name="Sealed">Whether the class is sealed, so it can have no finalizer for disposing to skip.</param>
internal readonly record struct ElementUses(bool Release, bool SetPaint, bool SetLayout, bool SetValue, bool Observes, bool Sealed);
