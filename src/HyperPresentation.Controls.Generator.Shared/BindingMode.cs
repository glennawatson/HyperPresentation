// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Generator;

/// <summary>Which way a binding carries values.</summary>
internal enum BindingMode
{
    /// <summary>From the view model to the element, following an observable.</summary>
    OneWay = 0,

    /// <summary>Both ways: the view model's values to the element and the user's changes back.</summary>
    TwoWay = 1,

    /// <summary>Read once when bound.</summary>
    OneTime = 2,
}
