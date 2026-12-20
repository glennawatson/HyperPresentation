// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>The items a path of a view model gives, however it gives them.</summary>
/// <param name="Collections">The C# for an observable of collections of the items.</param>
/// <param name="Item">The item type.</param>
[DebuggerDisplay("ItemsPlan: {Item}")]
internal sealed record ItemsPlan(string Collections, ITypeSymbol Item);
