// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using ReactiveUI.Primitives.Concurrency;

namespace HyperPresentation.Controls.Hosting;

/// <summary>
/// The sequencer of the thread that pumps a window. Give it to an operator such as <c>ObserveOn</c> to bring values from any thread to the
/// elements' thread; what is already on that thread runs at once, and the rest waits its turn in the window's loop.
/// </summary>
/// <param name="context">The context of the thread.</param>
[DebuggerDisplay("ContextSequencer: {_context}")]
public sealed class ContextSequencer(SynchronizationContext context) : ISequencer, IThreadAffineSequencer
{
    /// <summary>The context of the thread.</summary>
    private readonly SynchronizationContext _context = context ?? throw new ArgumentNullException(nameof(context));

    /// <summary>Posts to the context.</summary>
    private readonly SynchronizationContextSequencer _posting = new(context);

    /// <summary>Gets the sequencer of the thread this is read on, or <see langword="null"/> for a thread with no context.</summary>
    public static ContextSequencer? Current => SynchronizationContext.Current switch
    {
        WindowSynchronizationContext window => window.Sequencer,
        { } other => new(other),
        null => null,
    };

    /// <inheritdoc/>
    public DateTimeOffset Now => _posting.Now;

    /// <inheritdoc/>
    public long Timestamp => _posting.Timestamp;

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Schedule(IWorkItem item) => _posting.Schedule(item);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Schedule(IWorkItem item, long dueTimestamp) => _posting.Schedule(item, dueTimestamp);

    /// <inheritdoc/>
    public bool CheckAccess() => _context is WindowSynchronizationContext window
        ? window.Thread == Environment.CurrentManagedThreadId
        : ReferenceEquals(SynchronizationContext.Current, _context);
}
