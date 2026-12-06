// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>What the fake portal does after it has taken a request.</summary>
public enum PortalAnswerKind
{
    /// <summary>The user chose the files in <see cref="PortalAnswer.Uris"/>.</summary>
    Chosen = 0,

    /// <summary>The user closed the chooser.</summary>
    Cancelled = 1,

    /// <summary>The user finished but the answer lists no files.</summary>
    Empty = 2,

    /// <summary>The portal sends no response, as if the chooser stayed open.</summary>
    Silent = 3,
}
