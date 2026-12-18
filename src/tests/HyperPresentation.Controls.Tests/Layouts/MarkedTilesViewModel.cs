// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;

namespace HyperPresentation.Controls.Tests.Layouts;

/// <summary>The view model MarkedTilesView.ui.json binds: the tiles of a gallery, and the ones marked.</summary>
public sealed class MarkedTilesViewModel : INotifyPropertyChanged
{
    /// <summary>Raises the change reports.</summary>
    private readonly Notifier _notifier = new();

    /// <inheritdoc/>
    public event PropertyChangedEventHandler? PropertyChanged
    {
        add => _notifier.Handlers += value;
        remove => _notifier.Handlers -= value;
    }

    /// <summary>Gets or sets the marked tiles.</summary>
    public IReadOnlyList<int> Marked
    {
        get;
        set
        {
            field = value;
            _notifier.Raise(this, nameof(Marked));
        }
    } = [];

    /// <summary>Gets or sets a value indicating whether tiles can be marked.</summary>
    public bool CanMark
    {
        get;
        set
        {
            field = value;
            _notifier.Raise(this, nameof(CanMark));
        }
    }
}
