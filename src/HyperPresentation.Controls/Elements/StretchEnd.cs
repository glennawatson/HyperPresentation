// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>What a media session does after a stretch of playing.</summary>
internal enum StretchEnd
{
    /// <summary>Wait for the next command.</summary>
    Wait = 0,

    /// <summary>Play again from the start.</summary>
    StartOver = 1,

    /// <summary>Say the media ended, then wait.</summary>
    Ended = 2,
}
