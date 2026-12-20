// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Core.Items;

/// <summary>Brings the items of a <see cref="LazyItems{T}"/> from where they come from. Disposing it ends whatever it is bringing.</summary>
/// <typeparam name="T">The item type.</typeparam>
internal interface IItemLoader<T> : IDisposable
{
    /// <summary>Brings more items, adding them to the list and saying when it has finished.</summary>
    /// <param name="items">The list, which is marked as loading.</param>
    /// <returns>A task that ends when there is nothing more to wait for.</returns>
    Task Load(LazyItems<T> items);
}
