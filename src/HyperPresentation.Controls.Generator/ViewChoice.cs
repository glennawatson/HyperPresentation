// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>A layout that can show a value, while a layout is read: its class, its view model type and how derived that type is.</summary>
/// <param name="ClassName">The layout's class.</param>
/// <param name="ViewModel">The layout's view model type.</param>
/// <param name="Depth">How many of the other candidates' view models it converts to.</param>
[DebuggerDisplay("ViewChoice: {ClassName}")]
internal sealed record ViewChoice(string ClassName, ITypeSymbol ViewModel, int Depth);
