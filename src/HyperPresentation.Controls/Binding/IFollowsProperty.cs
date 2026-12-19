// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Binding;

/// <summary>Something that shows the value of one property of an object and is told when the object reports a change to it.</summary>
internal interface IFollowsProperty
{
    /// <summary>Gets the property's name.</summary>
    string PropertyName { get; }

    /// <summary>Reads the property again after a report.</summary>
    /// <param name="source">The object that reported. A report still on its way when the follower moved to another object is ignored.</param>
    void OnChanged(object source);
}
