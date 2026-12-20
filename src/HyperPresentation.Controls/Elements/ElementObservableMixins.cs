// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using HyperPresentation.Controls.Binding;
using ReactiveUI.Primitives.Advanced;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// The observables of the properties every element, panel and view of rows has. The build writes one for each property a control adds, such
/// as <c>WhenValueChanged</c> for a slider's <c>Value</c>. Each gives the value the property has now, then each new one, whoever changes it;
/// a signal such as a slider's <see cref="Slider.ValueChanged"/> tells only of what the user does.
/// </summary>
public static class ElementObservableMixins
{
    /// <summary>The observables of one element.</summary>
    /// <param name="element">The element.</param>
    extension(IElement element)
    {
        /// <summary>Gets every change of any property of the element, with the property's name. To follow one property, use its own observable.</summary>
        public IObservable<PropertyChangedEventArgs> WhenAnyPropertyChanged => new FromEventConversionSignal<PropertyChangedEventHandler, PropertyChangedEventHandler, PropertyChangedEventArgs>(
            static handler => handler,
            handler => element.PropertyChanged += handler,
            handler => element.PropertyChanged -= handler,
            static observer => (_, change) => observer.OnNext(change),
            null);

        /// <summary>Gets the values of <see cref="IElement.IsEnabled"/>.</summary>
        public IObservable<bool> WhenIsEnabledChanged => PropertyChanges.Observe(element, nameof(IElement.IsEnabled), static e => e.IsEnabled);

        /// <summary>Gets the values of <see cref="IElement.IsVisible"/>.</summary>
        public IObservable<bool> WhenIsVisibleChanged => PropertyChanges.Observe(element, nameof(IElement.IsVisible), static e => e.IsVisible);

        /// <summary>Gets the values of <see cref="IElement.Width"/>.</summary>
        public IObservable<double> WhenWidthChanged => PropertyChanges.Observe(element, nameof(IElement.Width), static e => e.Width);

        /// <summary>Gets the values of <see cref="IElement.Height"/>.</summary>
        public IObservable<double> WhenHeightChanged => PropertyChanges.Observe(element, nameof(IElement.Height), static e => e.Height);

        /// <summary>Gets the values of <see cref="IElement.Grow"/>.</summary>
        public IObservable<double> WhenGrowChanged => PropertyChanges.Observe(element, nameof(IElement.Grow), static e => e.Grow);

        /// <summary>Gets the values of <see cref="IElement.Dock"/>.</summary>
        public IObservable<DockSide> WhenDockChanged => PropertyChanges.Observe(element, nameof(IElement.Dock), static e => e.Dock);

        /// <summary>Gets the values of <see cref="IElement.Opacity"/>.</summary>
        public IObservable<double> WhenOpacityChanged => PropertyChanges.Observe(element, nameof(IElement.Opacity), static e => e.Opacity);

        /// <summary>Gets the values of <see cref="IElement.OffsetX"/>.</summary>
        public IObservable<double> WhenOffsetXChanged => PropertyChanges.Observe(element, nameof(IElement.OffsetX), static e => e.OffsetX);

        /// <summary>Gets the values of <see cref="IElement.OffsetY"/>.</summary>
        public IObservable<double> WhenOffsetYChanged => PropertyChanges.Observe(element, nameof(IElement.OffsetY), static e => e.OffsetY);

        /// <summary>Gets the values of <see cref="IElement.ToolTip"/>.</summary>
        public IObservable<string> WhenToolTipChanged => PropertyChanges.Observe(element, nameof(IElement.ToolTip), static e => e.ToolTip);

        /// <summary>Gets the values of <see cref="IElement.AccessibleName"/>.</summary>
        public IObservable<string> WhenAccessibleNameChanged => PropertyChanges.Observe(element, nameof(IElement.AccessibleName), static e => e.AccessibleName);

        /// <summary>Gets the values of <see cref="IElement.AccessibleDescription"/>.</summary>
        public IObservable<string> WhenAccessibleDescriptionChanged => PropertyChanges.Observe(element, nameof(IElement.AccessibleDescription), static e => e.AccessibleDescription);

        /// <summary>Gets the values of <see cref="IElement.AccessibleHint"/>.</summary>
        public IObservable<string> WhenAccessibleHintChanged => PropertyChanges.Observe(element, nameof(IElement.AccessibleHint), static e => e.AccessibleHint);

        /// <summary>Gets the values of <see cref="IElement.AccessibleHeadingLevel"/>.</summary>
        public IObservable<int> WhenAccessibleHeadingLevelChanged => PropertyChanges.Observe(element, nameof(IElement.AccessibleHeadingLevel), static e => e.AccessibleHeadingLevel);

        /// <summary>Gets the values of <see cref="IElement.AccessibleLandmark"/>.</summary>
        public IObservable<AccessibleLandmark> WhenAccessibleLandmarkChanged => PropertyChanges.Observe(element, nameof(IElement.AccessibleLandmark), static e => e.AccessibleLandmark);

        /// <summary>Gets the values of <see cref="IElement.IsDecorative"/>.</summary>
        public IObservable<bool> WhenIsDecorativeChanged => PropertyChanges.Observe(element, nameof(IElement.IsDecorative), static e => e.IsDecorative);

        /// <summary>Gets the values of <see cref="IElement.AnnouncesChanges"/>.</summary>
        public IObservable<bool> WhenAnnouncesChangesChanged => PropertyChanges.Observe(element, nameof(IElement.AnnouncesChanges), static e => e.AnnouncesChanges);

        /// <summary>Gets the values of <see cref="IElement.Style"/>.</summary>
        public IObservable<string> WhenStyleChanged => PropertyChanges.Observe(element, nameof(IElement.Style), static e => e.Style);

        /// <summary>Gets the values of <see cref="IElement.ContextMenu"/>.</summary>
        public IObservable<Menu?> WhenContextMenuChanged => PropertyChanges.Observe(element, nameof(IElement.ContextMenu), static e => e.ContextMenu);
    }

    /// <summary>The observables of one panel.</summary>
    /// <param name="element">The element.</param>
    extension(IPanel element)
    {
        /// <summary>Gets the values of <see cref="IPanel.Spacing"/>.</summary>
        public IObservable<double> WhenSpacingChanged => PropertyChanges.Observe(element, nameof(IPanel.Spacing), static e => e.Spacing);

        /// <summary>Gets the values of <see cref="IPanel.Padding"/>.</summary>
        public IObservable<double> WhenPaddingChanged => PropertyChanges.Observe(element, nameof(IPanel.Padding), static e => e.Padding);
    }

    /// <summary>The observables of one view of rows.</summary>
    /// <param name="element">The element.</param>
    extension(IRowView element)
    {
        /// <summary>Gets the values of <see cref="IRowView.VisibleRows"/>.</summary>
        public IObservable<int> WhenVisibleRowsChanged => PropertyChanges.Observe(element, nameof(IRowView.VisibleRows), static e => e.VisibleRows);

        /// <summary>Gets the values of <see cref="IRowView.BarVisibility"/>.</summary>
        public IObservable<ScrollBarVisibility> WhenBarVisibilityChanged => PropertyChanges.Observe(element, nameof(IRowView.BarVisibility), static e => e.BarVisibility);

        /// <summary>Gets the values of <see cref="IRowView.ScrollStep"/>.</summary>
        public IObservable<double> WhenScrollStepChanged => PropertyChanges.Observe(element, nameof(IRowView.ScrollStep), static e => e.ScrollStep);

        /// <summary>Gets the values of <see cref="IRowView.ThumbSize"/>.</summary>
        public IObservable<double> WhenThumbSizeChanged => PropertyChanges.Observe(element, nameof(IRowView.ThumbSize), static e => e.ThumbSize);

        /// <summary>Gets the values of <see cref="IRowView.FollowsSelection"/>.</summary>
        public IObservable<bool> WhenFollowsSelectionChanged => PropertyChanges.Observe(element, nameof(IRowView.FollowsSelection), static e => e.FollowsSelection);
    }
}
