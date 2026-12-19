// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>Finds what plays after a piece of media.</summary>
internal static class MediaOrder
{
    /// <summary>Says what follows a stretch. A loop never ends: a command given as a pass ran out is taken instead of the next pass.</summary>
    /// <param name="ranOut">Whether the stretch was playing and reached the end of the media.</param>
    /// <param name="loop">Whether the media is to loop.</param>
    /// <param name="commandWaiting">Whether the user has given a command not yet taken.</param>
    /// <returns>What to do.</returns>
    internal static StretchEnd After(bool ranOut, bool loop, bool commandWaiting)
    {
        if (!ranOut)
        {
            return StretchEnd.Wait;
        }

        if (!loop)
        {
            return StretchEnd.Ended;
        }

        return commandWaiting ? StretchEnd.Wait : StretchEnd.StartOver;
    }
}
