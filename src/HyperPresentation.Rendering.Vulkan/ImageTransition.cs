// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Rendering.Vulkan.Interop;

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>
/// What a barrier on an image changes: its layout, the access that must finish and the access that waits, the pipeline stages of
/// both, and optionally the queue family that owns the image before and after.
/// </summary>
/// <param name="OldLayout">The layout before.</param>
/// <param name="NewLayout">The layout after.</param>
/// <param name="SourceAccess">The access that must finish first.</param>
/// <param name="DestinationAccess">The access that waits.</param>
/// <param name="SourceStage">The pipeline stages that must finish first.</param>
/// <param name="DestinationStage">The pipeline stages that wait.</param>
/// <param name="SourceQueueFamily">The queue family that releases the image, or <c>VK_QUEUE_FAMILY_IGNORED</c> when ownership stays.</param>
/// <param name="DestinationQueueFamily">The queue family that acquires the image, or <c>VK_QUEUE_FAMILY_IGNORED</c> when ownership stays.</param>
[DebuggerDisplay("ImageTransition {OldLayout} to {NewLayout}")]
public readonly record struct ImageTransition(
    uint OldLayout,
    uint NewLayout,
    uint SourceAccess,
    uint DestinationAccess,
    uint SourceStage,
    uint DestinationStage,
    uint SourceQueueFamily,
    uint DestinationQueueFamily)
{
    /// <summary>Initializes a new instance of the <see cref="ImageTransition"/> struct for a barrier that does not move the image to another queue family.</summary>
    /// <param name="oldLayout">The layout before.</param>
    /// <param name="newLayout">The layout after.</param>
    /// <param name="sourceAccess">The access that must finish first.</param>
    /// <param name="destinationAccess">The access that waits.</param>
    /// <param name="sourceStage">The pipeline stages that must finish first.</param>
    /// <param name="destinationStage">The pipeline stages that wait.</param>
    public ImageTransition(uint oldLayout, uint newLayout, uint sourceAccess, uint destinationAccess, uint sourceStage, uint destinationStage)
        : this(oldLayout, newLayout, sourceAccess, destinationAccess, sourceStage, destinationStage, VkEnums.QueueFamilyIgnored, VkEnums.QueueFamilyIgnored)
    {
    }
}
