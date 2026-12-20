// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;

namespace HyperPresentation.Controls.Tests.PropertySamples;

/// <summary>The colours a reader can have.</summary>
public enum ReaderTheme
{
    /// <summary>Black on white.</summary>
    [Description("Paper white")]
    Light = 0,

    /// <summary>Light on a soft dark.</summary>
    SoftDark = 1,
}
