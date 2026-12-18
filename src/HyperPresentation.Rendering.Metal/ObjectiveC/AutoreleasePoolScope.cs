// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Rendering.Metal.Interop;

namespace HyperPresentation.Rendering.Metal.ObjectiveC;

/// <summary>
/// An autorelease pool for one operation, pushed with <c>objc_autoreleasePoolPush</c> and popped once when disposed, so autoreleased
/// results die at the end of the operation. Pools pop in the reverse order they were pushed, which a <c>using</c> scope keeps, and it
/// allocates nothing, unlike a new <c>NSAutoreleasePool</c>.
/// </summary>
[DebuggerDisplay("AutoreleasePoolScope: {_pool}")]
public ref struct AutoreleasePoolScope
{
    /// <summary>The pool, or 0 once popped.</summary>
    private nint _pool;

    /// <summary>Initializes a new instance of the <see cref="AutoreleasePoolScope"/> struct over a pool already pushed.</summary>
    /// <param name="pool">The pool.</param>
    private AutoreleasePoolScope(nint pool) => _pool = pool;

    /// <summary>Pushes a pool.</summary>
    /// <returns>The scope, which pops the pool when disposed.</returns>
    public static AutoreleasePoolScope Push() => new(NativeMethods.AutoreleasePoolPush());

    /// <summary>Pops the pool, once.</summary>
    public void Dispose()
    {
        if (_pool == 0)
        {
            return;
        }

        NativeMethods.AutoreleasePoolPop(_pool);
        _pool = 0;
    }
}
