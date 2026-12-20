// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Core.Items;

/// <summary>
/// A list whose items are not all here yet. A list control shows what is here, reads only the rows in view, and asks for more as
/// the person nears the end. Implement it, with <see cref="System.Collections.Specialized.INotifyCollectionChanged"/> to say what
/// arrived, to give a list control items from a source of your own.
/// </summary>
/// <typeparam name="T">The item type.</typeparam>
public interface ILazyItems<T> : IReadOnlyList<T?>
{
    /// <summary>Gets a value indicating whether more items can be asked for.</summary>
    bool HasMore { get; }

    /// <summary>Gets a value indicating whether items are on their way.</summary>
    bool IsLoading { get; }

    /// <summary>Asks for the next items. Does nothing while items are on their way or when there are no more.</summary>
    void LoadMore();

    /// <summary>Gets the place of an item that is here, without asking for any.</summary>
    /// <param name="item">The item.</param>
    /// <returns>Its place, or -1.</returns>
    int IndexOf(T item);
}
