// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Platform.Windows.Accessibility;

namespace HyperPresentation.Windowing.Tests;

/// <summary>A bridge that publishes nothing but answers the request for a window's accessible object the way a test sets it to, and notes what the window told it.</summary>
[SupportedOSPlatform("windows")]
internal sealed class AnsweringAccessibilityBridge : IWin32AccessibilityBridge
{
    /// <summary>The answer given when <see cref="Answers"/> is set.</summary>
    internal const nint Answer = 77;

    /// <inheritdoc/>
    public bool IsAssistiveTechnologyActive => false;

    /// <summary>Gets or sets a value indicating whether the bridge answers requests for the accessible object.</summary>
    internal bool Answers { get; set; }

    /// <summary>Gets the window the bridge was told about.</summary>
    internal long Window { get; private set; }

    /// <summary>Gets a value indicating whether the bridge was disposed.</summary>
    internal bool Disposed { get; private set; }

    /// <inheritdoc/>
    public void Attach(IAccessibleTree tree)
    {
        // There is no tree to publish.
    }

    /// <inheritdoc/>
    public void AttachWindow(long window) => Window = window;

    /// <inheritdoc/>
    public bool TryAnswerGetObject(long window, nuint primary, nint secondary, out nint result)
    {
        result = Answers ? Answer : 0;
        return Answers;
    }

    /// <inheritdoc/>
    public void Dispose() => Disposed = true;
}
