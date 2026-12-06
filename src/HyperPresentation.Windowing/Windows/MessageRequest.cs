// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Windowing.Windows;

/// <summary>A message box to show: the system's own where it has one, so it reads, sounds and orders its buttons as the platform does.</summary>
/// <param name="Title">The heading.</param>
/// <param name="Message">The text under the heading.</param>
/// <param name="Kind">What the message is about.</param>
/// <param name="Buttons">The buttons offered.</param>
[DebuggerDisplay("MessageRequest {Title}")]
public sealed record MessageRequest(string Title, string Message, MessageKind Kind, MessageButtons Buttons)
{
    /// <summary>Gets the answer when the box is closed without a choice: Cancel where there is one, else No, else OK.</summary>
    public MessageResult Dismissed => Buttons switch
    {
        MessageButtons.YesNo => MessageResult.No,
        MessageButtons.Ok => MessageResult.Ok,
        _ => MessageResult.Cancel,
    };
}
