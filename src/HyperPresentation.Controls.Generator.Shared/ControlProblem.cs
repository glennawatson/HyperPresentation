// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Controls.Generator;

/// <summary>Something wrong with a control's declaration.</summary>
/// <param name="Span">Where it is.</param>
/// <param name="Message">What is wrong.</param>
[DebuggerDisplay("ControlProblem: {Message}")]
internal sealed record ControlProblem(TextSpan Span, string Message);
