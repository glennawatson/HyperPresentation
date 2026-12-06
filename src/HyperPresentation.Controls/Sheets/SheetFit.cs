// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Sheets;

/// <summary>What a sheet view's zoom follows as the view changes size.</summary>
public enum SheetFit
{
    /// <summary>The zoom stays as it was set.</summary>
    None = 0,

    /// <summary>The widest row of sheets fills the view's width.</summary>
    Width = 1,

    /// <summary>The largest sheet fits whole in the view.</summary>
    Page = 2,
}
