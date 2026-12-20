// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>Rows that are read as they are looked at, so only the first of them are measured to find how wide an element needs to be.</summary>
internal interface IMeasuredRows
{
    /// <summary>Gets how many rows to measure.</summary>
    int MeasuredRows { get; }
}
