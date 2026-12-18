// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Blocks;

namespace HyperPresentation.Controls.Elements;

/// <summary>One run of a <see cref="RichLabel"/> being placed on lines.</summary>
/// <param name="Runs">All the label's runs.</param>
/// <param name="Typography">How the text is set.</param>
/// <param name="Run">The run being placed.</param>
/// <param name="Width">The width a line may take.</param>
/// <param name="Start">Where the run starts in the text without marks.</param>
[DebuggerDisplay("RichRunAt: run {Run} at {Start}")]
public readonly record struct RichRunAt(RichRun[] Runs, TextTypography Typography, int Run, double Width, int Start);
