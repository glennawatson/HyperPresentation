// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace HyperPresentation.Example;

/// <summary>The hand-written half of the settings view; the generator writes the rest from SettingsView.ui.json.</summary>
[DebuggerDisplay("SettingsView")]
public sealed partial class SettingsView : IDisposable
{
    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => Content.Dispose();
}
