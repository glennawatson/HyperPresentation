// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Windows;

/// <summary>What a message box is about, which picks its icon and how the system sounds it.</summary>
public enum MessageKind
{
    /// <summary>Something to know.</summary>
    Information = 0,

    /// <summary>A question to answer.</summary>
    Question = 1,

    /// <summary>Something that may go wrong.</summary>
    Warning = 2,

    /// <summary>Something that went wrong.</summary>
    Error = 3,
}
