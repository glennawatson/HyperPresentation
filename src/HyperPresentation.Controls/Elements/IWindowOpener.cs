// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>Opens trees in windows of their own, alongside the window that asks, such as a second window onto the same app.</summary>
public interface IWindowOpener
{
    /// <summary>Opens a tree in a new window.</summary>
    /// <param name="content">The tree, which must not be in another host.</param>
    /// <param name="owned">What goes with the window, such as the tree's bindings; disposed once the window closes.</param>
    /// <returns>
    /// A cold signal: subscribing opens the window, which gives <see langword="true"/> and completes once the user closes it.
    /// Unsubscribing first closes the window.
    /// </returns>
    IObservable<bool> Open(IElement content, IDisposable owned);
}
