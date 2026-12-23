// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Automation;

/// <summary>Somewhere elements can be looked for: a whole page, or the elements below a locator's own.</summary>
public interface IUiScope
{
    /// <summary>Makes a locator for the elements a query finds here. Nothing is looked up until the locator is used.</summary>
    /// <param name="query">What to look for.</param>
    /// <returns>The locator.</returns>
    UiLocator Locate(UiQuery query);
}
