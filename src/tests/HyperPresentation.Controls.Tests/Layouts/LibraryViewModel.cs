// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.ComponentModel;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Layouts;

/// <summary>
/// The view model LibraryView.ui.json binds: a collection of books shown as tabs, the selected book followed through change
/// reports, commands, and requests for a question and for files.
/// </summary>
public sealed class LibraryViewModel : INotifyPropertyChanged
{
    /// <summary>Raises the change reports.</summary>
    private readonly Notifier _notifier = new();

    /// <inheritdoc/>
    public event PropertyChangedEventHandler? PropertyChanged
    {
        add => _notifier.Handlers += value;
        remove => _notifier.Handlers -= value;
    }

    /// <summary>Gets the books.</summary>
    public ObservableCollection<BookViewModel> Books { get; } = [];

    /// <summary>Gets or sets the selected book.</summary>
    public BookViewModel? Selected
    {
        get;
        set
        {
            field = value;
            _notifier.Raise(this, nameof(Selected));
        }
    }

    /// <summary>Gets the command that removes the selected book.</summary>
    public TestCommand<BookViewModel> Remove { get; } = new();

    /// <summary>Gets the command that adds a book, which takes no parameter.</summary>
    public TestCommand<RxVoid> Add { get; } = new();

    /// <summary>Gets the request for a yes or no answer.</summary>
    public Request<Question, bool> Confirm { get; } = new();

    /// <summary>Gets the request for files to open.</summary>
    public Request<RxVoid, string[]> PickFiles { get; } = new();

    /// <summary>Gets the books asked to close, in order.</summary>
    public List<BookViewModel> Closed { get; } = [];

    /// <summary>Closes a book.</summary>
    /// <param name="book">The book.</param>
    public void Close(BookViewModel book) => Closed.Add(book);
}
