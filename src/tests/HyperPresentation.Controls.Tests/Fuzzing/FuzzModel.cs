// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>A view model whose property can fail to be read.</summary>
internal sealed class FuzzModel : INotifyPropertyChanged
{
    /// <inheritdoc/>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Gets or sets a value indicating whether the value cannot be read.</summary>
    internal bool Broken { get; set; }

    /// <summary>Gets the value.</summary>
    /// <exception cref="InvalidOperationException">It cannot be read.</exception>
    internal int Value => Broken ? throw new InvalidOperationException("The value cannot be read.") : 1;

    /// <summary>Tells of a change.</summary>
    /// <param name="name">The property, or <see langword="null"/> for all of them.</param>
    internal void Tell(string? name) => PropertyChanged?.Invoke(this, new(name));
}
