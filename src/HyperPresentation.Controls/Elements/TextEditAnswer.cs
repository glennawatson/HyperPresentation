// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>What a <see cref="TextEditHandler"/> decides about an edit before it lands.</summary>
public enum TextEditAnswer
{
    /// <summary>Let the edit land as proposed.</summary>
    Accept = 0,

    /// <summary>Drop the edit. The text, the caret and the selection stay as they are.</summary>
    Refuse = 1,

    /// <summary>Put the verdict's text where the edit's inserted text would have gone.</summary>
    Replace = 2,
}
