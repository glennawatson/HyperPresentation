// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace HyperPresentation.Windowing.Windows;

/// <summary>Something the system is about to do, which waits for the app's answer.</summary>
[DebuggerDisplay("SystemNotice: Cancel = {Cancel}")]
public sealed class SystemNotice
{
    /// <summary>What waits for the app's answer, until it has been told.</summary>
    private Action<SystemNotice>? _answered;

    /// <summary>Initializes a new instance of the <see cref="SystemNotice"/> class.</summary>
    /// <param name="answered">Called once when the app has had its say, or <see langword="null"/> when nothing waits.</param>
    public SystemNotice(Action<SystemNotice>? answered) => _answered = answered;

    /// <summary>Gets or sets a value indicating whether the app asks the system not to go on. Only the end of a session can be refused.</summary>
    public bool Cancel { get; set; }

    /// <summary>Tells the system the app has had its say. Only the first call does anything.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Answer() => Interlocked.Exchange(ref _answered, null)?.Invoke(this);
}
