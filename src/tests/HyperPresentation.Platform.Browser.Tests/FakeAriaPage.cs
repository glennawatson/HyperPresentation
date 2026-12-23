// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Platform.Browser.Tests;

/// <summary>An ARIA mirror with no page, which notes each call it is given and lets a test use an element as a screen reader does.</summary>
internal sealed class FakeAriaPage : IAriaPage
{
    /// <summary>What the bridge gave to be called with.</summary>
    private Action<int>? _activated;

    /// <summary>Gets the calls so far, each as its name and arguments.</summary>
    public List<string> Calls { get; } = [];

    /// <summary>Gets the attributes each element was last given, by the element's number.</summary>
    public Dictionary<int, string> Attributes { get; } = [];

    /// <summary>Gets a value indicating whether the mirror was disposed.</summary>
    public bool IsDisposed { get; private set; }

    /// <inheritdoc/>
    public void Listen(Action<int> activated) => _activated = activated;

    /// <inheritdoc/>
    public void SetElement(int id, in AriaElement element)
    {
        Calls.Add($"set {id} [{element.Role}] [{element.Label}] [{element.Text}] [{element.Description}]");
        Attributes[id] = element.Attributes;
    }

    /// <inheritdoc/>
    public void SetChildren(int id, ReadOnlySpan<int> children) => Calls.Add($"children {id} [{string.Join(',', children.ToArray())}]");

    /// <inheritdoc/>
    public void SetRoot(int id) => Calls.Add($"root {id}");

    /// <inheritdoc/>
    public void Remove(int id) => Calls.Add($"remove {id}");

    /// <inheritdoc/>
    public void SetFocus(int id) => Calls.Add($"focus {id}");

    /// <inheritdoc/>
    public void Announce(string message) => Calls.Add($"announce {message}");

    /// <inheritdoc/>
    public void Dispose() => IsDisposed = true;

    /// <summary>Uses an element as a screen reader does.</summary>
    /// <param name="id">The element's number.</param>
    internal void Activate(int id) => _activated?.Invoke(id);
}
