// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Binding;

/// <summary>The element that shows the rows of a binding, and how it takes them.</summary>
/// <typeparam name="TRow">What a row is made of.</typeparam>
/// <param name="Element">The element.</param>
/// <param name="Show">Gives it its rows.</param>
/// <param name="Select">Chooses a row, or none with -1.</param>
/// <param name="Activated">The rows the user opens, or <see langword="null"/>.</param>
[DebuggerDisplay("RowsTarget: {Element}")]
internal sealed record RowsTarget<TRow>(IElement Element, Action<IReadOnlyList<TRow>> Show, Action<int> Select, IObservable<int>? Activated);
