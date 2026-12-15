// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>How a source of sheets answers.</summary>
/// <param name="Prepare">How a sheet is prepared: at once, later, failing, throwing, never, or for want of memory.</param>
/// <param name="Render">How a tile is drawn: drawn, refused, or thrown away for a reason.</param>
/// <param name="Ahead">Whether work ahead of time succeeds.</param>
internal sealed record SourceBehaviour(int Prepare, int Render, bool Ahead);
