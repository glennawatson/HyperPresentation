// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Binding;

/// <summary>A collection about to be shown, and what to end once it no longer is.</summary>
/// <typeparam name="TItem">The item type.</typeparam>
/// <param name="Collection">The collection, or <see langword="null"/>.</param>
/// <param name="Owned">What to end, or <see langword="null"/> when the collection is the view model's own.</param>
[DebuggerDisplay("OpenedItems: {Collection}")]
internal readonly record struct OpenedItems<TItem>(IEnumerable<TItem?>? Collection, IDisposable? Owned);
