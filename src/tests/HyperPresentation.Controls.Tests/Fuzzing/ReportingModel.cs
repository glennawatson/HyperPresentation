// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using HyperPresentation.Controls.Tests.Layouts;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>An object whose change reports a fuzz test raises at will, with any property name.</summary>
public sealed class ReportingModel : INotifyPropertyChanged
{
    /// <summary>Raises the change reports.</summary>
    private readonly Notifier _notifier = new();

    /// <inheritdoc/>
    public event PropertyChangedEventHandler? PropertyChanged
    {
        add => _notifier.Handlers += value;
        remove => _notifier.Handlers -= value;
    }

    /// <summary>Gets or sets the value the followed property reads.</summary>
    public int Value { get; set; }

    /// <summary>Gets a value indicating whether anything follows the reports.</summary>
    public bool IsFollowed => _notifier.Handlers is not null;

    /// <summary>Reports a change.</summary>
    /// <param name="name">The name reported, which may be empty or none.</param>
    public void Report(string? name) => _notifier.Handlers?.Invoke(this, new(name));
}
