// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;

namespace HyperPresentation.Controls.Tests.Layouts;

/// <summary>Raises property change reports for the test view models, which hold one each.</summary>
public sealed class Notifier
{
    /// <summary>Gets or sets the reports' handlers.</summary>
    public PropertyChangedEventHandler? Handlers { get; set; }

    /// <summary>Reports a change of one property.</summary>
    /// <param name="sender">The object that changed.</param>
    /// <param name="name">The property's name.</param>
    public void Raise(object sender, string name) => Handlers?.Invoke(sender, new(name));
}
