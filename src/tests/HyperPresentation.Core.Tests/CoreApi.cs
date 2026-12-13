// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Layout;
using HyperPresentation.Testing;

namespace HyperPresentation.Core.Tests;

/// <summary>The core library's public API as the test generator writes it: a call of every member, and what is left to other tests.</summary>
[FuzzPublicApi(typeof(LayoutRect))]
[FuzzExplained("LazySequence.Concat", "Generic over the signal's values; LazySequenceFuzzTests checks it against a list model.")]
[FuzzExplained("NativeLibraries.TryLoad", NativeLoading)]
internal static partial class CoreApi
{
    /// <summary>Why loading native libraries is left to its own test.</summary>
    private const string NativeLoading =
        "Loads native libraries by name into the test process, which random names could do with any library on the machine; NativeLibrariesTests fuzzes it with lists of real and missing names.";
}
