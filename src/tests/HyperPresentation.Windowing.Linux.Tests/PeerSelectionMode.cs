// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Tests;

/// <summary>How the test's second X connection answers a request for a selection it owns.</summary>
public enum PeerSelectionMode
{
    /// <summary>It gives the text as UTF-8.</summary>
    Text = 0,

    /// <summary>It refuses with no property.</summary>
    Refuse = 1,

    /// <summary>It answers with a property that is not bytes of text.</summary>
    WrongFormat = 2,

    /// <summary>It does not answer.</summary>
    Silent = 3,

    /// <summary>It says the answer is in a property, but writes nothing there.</summary>
    Missing = 4,
}
