// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;

namespace HyperPresentation.Controls.Tests.Layouts;

/// <summary>A book in the library, a view model that reports changes to its properties.</summary>
/// <param name="title">The title it starts with.</param>
public sealed class BookViewModel(string title) : INotifyPropertyChanged
{
    /// <summary>Raises the change reports.</summary>
    private readonly Notifier _notifier = new();

    /// <inheritdoc/>
    public event PropertyChangedEventHandler? PropertyChanged
    {
        add => _notifier.Handlers += value;
        remove => _notifier.Handlers -= value;
    }

    /// <summary>Gets or sets the title.</summary>
    public string Title
    {
        get;
        set
        {
            field = value;
            _notifier.Raise(this, nameof(Title));
        }
    } = title;

    /// <summary>Gets a value indicating whether anything follows the book's changes.</summary>
    public bool IsFollowed => _notifier.Handlers is not null;
}
