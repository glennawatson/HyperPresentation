// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Tests.PropertySamples;

/// <summary>Settings derived from others, with one more: a grid given them as a <see cref="ReaderSettings"/> still shows it.</summary>
public sealed class NovelSettings : ReaderSettings
{
    /// <summary>Gets or sets the chapter.</summary>
    public int Chapter
    {
        get;
        set => Set(ref field, value);
    }
}
