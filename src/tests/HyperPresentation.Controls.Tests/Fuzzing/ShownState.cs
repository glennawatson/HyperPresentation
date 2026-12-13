// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Where a window a window group case asked for is.</summary>
internal enum ShownState
{
    /// <summary>The window is open.</summary>
    Open = 0,

    /// <summary>The user or the app closed it, so its signal ended.</summary>
    Closed = 1,

    /// <summary>Its subscriber let go, which closed it without a word from its signal.</summary>
    LetGo = 2,
}
