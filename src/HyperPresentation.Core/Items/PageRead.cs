// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Core.Items;

/// <summary>What one read of a <see cref="IPageReader{T}"/> gave.</summary>
/// <typeparam name="T">The item type.</typeparam>
/// <param name="Items">The items, which nothing changes afterwards.</param>
/// <param name="IsLast">Whether no more follow.</param>
internal readonly record struct PageRead<T>(IReadOnlyList<T> Items, bool IsLast);
