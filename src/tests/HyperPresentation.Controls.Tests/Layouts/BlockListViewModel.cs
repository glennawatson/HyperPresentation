// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using HyperPresentation.Controls.Blocks;

namespace HyperPresentation.Controls.Tests.Layouts;

/// <summary>The view model BlockListView.ui.json binds: the text, the matches in it, the current block, the first one on the screen and what was chosen.</summary>
public sealed class BlockListViewModel : INotifyPropertyChanged
{
    /// <summary>Raises the change reports.</summary>
    private readonly Notifier _notifier = new();

    /// <inheritdoc/>
    public event PropertyChangedEventHandler? PropertyChanged
    {
        add => _notifier.Handlers += value;
        remove => _notifier.Handlers -= value;
    }

    /// <summary>Gets or sets where the blocks come from.</summary>
    public IBlockSource? Text
    {
        get;
        set
        {
            field = value;
            _notifier.Raise(this, nameof(Text));
        }
    }

    /// <summary>Gets or sets the matches to highlight.</summary>
    public IReadOnlyList<TextHighlight> Matches
    {
        get;
        set
        {
            field = value;
            _notifier.Raise(this, nameof(Matches));
        }
    } = [];

    /// <summary>Gets or sets the current block.</summary>
    public int Selected
    {
        get;
        set
        {
            field = value;
            _notifier.Raise(this, nameof(Selected));
        }
    } = -1;

    /// <summary>Gets or sets the first block on the screen.</summary>
    public int Position
    {
        get;
        set
        {
            field = value;
            _notifier.Raise(this, nameof(Position));
        }
    }

    /// <summary>Gets the blocks that were chosen.</summary>
    public List<int> Opened { get; } = [];

    /// <summary>Opens a block the user chose.</summary>
    /// <param name="block">The block.</param>
    public void Open(int block) => Opened.Add(block);
}
