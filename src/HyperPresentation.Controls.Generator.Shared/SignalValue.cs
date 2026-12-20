// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>What a signal hands the view model, while a layout is read: the type and the C# that gives it from the signal's <c>value</c>.</summary>
/// <param name="Type">The type handed on.</param>
/// <param name="Code">The C# that gives it.</param>
[DebuggerDisplay("SignalValue: {Code}")]
internal sealed record SignalValue(ITypeSymbol Type, string Code);
