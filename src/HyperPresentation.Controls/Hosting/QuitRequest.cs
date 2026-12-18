// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Hosting;

/// <summary>A person's request to close a window, which a subscriber may refuse.</summary>
[DebuggerDisplay("QuitRequest: {Cancel}")]
public sealed class QuitRequest
{
    /// <summary>Gets or sets a value indicating whether the window stays open, such as to ask about unsaved work first.</summary>
    public bool Cancel { get; set; }
}
