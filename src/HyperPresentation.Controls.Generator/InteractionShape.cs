// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>The input and output types of a view model's request for a dialog, while a layout is read.</summary>
/// <param name="Input">The type of what the request carries.</param>
/// <param name="Output">The type of the answer.</param>
[DebuggerDisplay("InteractionShape: {Input} to {Output}")]
internal sealed record InteractionShape(ITypeSymbol Input, ITypeSymbol Output);
