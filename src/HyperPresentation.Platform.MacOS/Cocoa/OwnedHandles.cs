// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>
/// Holds the native objects one operation made and gives each back exactly once, newest first, when the scope ends, even when a later
/// step fails. It follows the Core Foundation create rule (https://developer.apple.com/library/archive/documentation/CoreFoundation/Conceptual/CFMemoryMgmt/Concepts/Ownership.html):
/// a function with Create in its name returns an object the caller owns and must release, and a failed create returns 0, which must
/// never be released because <c>CFRelease(NULL)</c> crashes. A <c>SafeHandle</c> per object would allocate on every frame, so a stack
/// scope over a <c>stackalloc</c> span does the same job.
/// </summary>
/// <typeparam name="TReleaser">The type that gives a hold back.</typeparam>
[DebuggerDisplay("OwnedHandles: {Count} held")]
public ref struct OwnedHandles<TReleaser>
    where TReleaser : class, IHandleReleaser
{
    /// <summary>Gives holds back.</summary>
    private readonly TReleaser _releaser;

    /// <summary>Where the handles are kept, oldest first. Its length is the most the scope holds.</summary>
    private readonly Span<nint> _handles;

    /// <summary>The number of handles held.</summary>
    private int _count;

    /// <summary>Initializes a new instance of the <see cref="OwnedHandles{TReleaser}"/> struct.</summary>
    /// <param name="releaser">Gives holds back.</param>
    /// <param name="storage">Room for the handles, such as a <c>stackalloc</c> span. It must outlive the scope.</param>
    public OwnedHandles(TReleaser releaser, Span<nint> storage)
    {
        _releaser = releaser;
        _handles = storage;
        _count = 0;
    }

    /// <summary>Gets the number of handles held.</summary>
    public readonly int Count => _count;

    /// <summary>Takes ownership of an object, unless the create call that made it failed.</summary>
    /// <param name="handle">The handle the create call returned, or 0 for a failure.</param>
    /// <returns>The same handle, so a step can use it.</returns>
    /// <exception cref="InvalidOperationException">The scope already holds as many handles as it has room for.</exception>
    public nint Add(nint handle)
    {
        if (handle == 0)
        {
            return 0;
        }

        if (_count == _handles.Length)
        {
            // The caller still owns the object, so it is given back before the scope refuses it.
            _releaser.Release(handle);
            throw new InvalidOperationException($"A scope holds at most {_handles.Length} native objects.");
        }

        _handles[_count] = handle;
        _count++;
        return handle;
    }

    /// <summary>Gives back every handle held, newest first.</summary>
    public void Dispose()
    {
        while (_count > 0)
        {
            _count--;
            _releaser.Release(_handles[_count]);
        }
    }
}
