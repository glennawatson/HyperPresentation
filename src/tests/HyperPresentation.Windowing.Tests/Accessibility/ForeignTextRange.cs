// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices.Marshalling;
using System.Runtime.Versioning;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Platform.Windows.Accessibility.Uia;
using ComVariant = HyperPresentation.Platform.Windows.Accessibility.Uia.ComVariant;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>A text range that is not one of this application's.</summary>
[GeneratedComClass]
[SupportedOSPlatform("windows")]
internal sealed partial class ForeignTextRange : ITextRangeProvider
{
    /// <inheritdoc/>
    public ITextRangeProvider Clone() => this;

    /// <inheritdoc/>
    public bool Compare(ITextRangeProvider range) => false;

    /// <inheritdoc/>
    public void CompareEndpoints(TextPatternRangeEndpoint endpoint, ITextRangeProvider targetRange, TextPatternRangeEndpoint targetEndpoint, out int order) => order = 0;

    /// <inheritdoc/>
    public void ExpandToEnclosingUnit(TextRangeUnit unit)
    {
        // A foreign range has no text to grow over.
    }

    /// <inheritdoc/>
    public ITextRangeProvider? FindAttribute(int attribute, ComVariant value, bool backward) => null;

    /// <inheritdoc/>
    public ITextRangeProvider? FindText(string text, bool backward, bool ignoreCase) => null;

    /// <inheritdoc/>
    public ComVariant GetAttributeValue(int attribute) => default;

    /// <inheritdoc/>
    public nint GetBoundingRectangles() => 0;

    /// <inheritdoc/>
    public IRawElementProviderSimple? GetEnclosingElement() => null;

    /// <inheritdoc/>
    public string GetText(int maxLength) => string.Empty;

    /// <inheritdoc/>
    public void Move(TextRangeUnit unit, int count, out int moved) => moved = 0;

    /// <inheritdoc/>
    public void MoveEndpointByUnit(TextPatternRangeEndpoint endpoint, TextRangeUnit unit, int count, out int moved) => moved = 0;

    /// <inheritdoc/>
    public void MoveEndpointByRange(TextPatternRangeEndpoint endpoint, ITextRangeProvider targetRange, TextPatternRangeEndpoint targetEndpoint)
    {
        // A foreign range has no endpoints to move.
    }

    /// <inheritdoc/>
    public void Select()
    {
        // A foreign range has nothing to select.
    }

    /// <inheritdoc/>
    public void AddToSelection()
    {
        // A foreign range has nothing to select.
    }

    /// <inheritdoc/>
    public void RemoveFromSelection()
    {
        // A foreign range has nothing to select.
    }

    /// <inheritdoc/>
    public void ScrollIntoView(bool alignToTop)
    {
        // A foreign range has no place to scroll to.
    }

    /// <inheritdoc/>
    public nint GetChildren() => 0;
}
