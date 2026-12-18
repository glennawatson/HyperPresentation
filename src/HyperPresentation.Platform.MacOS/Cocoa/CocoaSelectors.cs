// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>
/// The selectors the Cocoa window, its menus, dialogs and accessibility bridge send, registered once when the type is first used and the
/// same for the life of the process. Registering a selector needs no framework loaded. Only a Mac can register them.
/// </summary>
[SupportedOSPlatform("macos26.0")]
public static class CocoaSelectors
{
    /// <summary>Gets <c>alloc</c>.</summary>
    public static ObjectiveCSelector Alloc { get; } = ObjectiveCSelector.Register("alloc"u8);

    /// <summary>Gets <c>init</c>.</summary>
    public static ObjectiveCSelector Init { get; } = ObjectiveCSelector.Register("init"u8);

    /// <summary>Gets <c>isKindOfClass:</c>.</summary>
    public static ObjectiveCSelector IsKindOfClass { get; } = ObjectiveCSelector.Register("isKindOfClass:"u8);

    /// <summary>Gets <c>sharedApplication</c>.</summary>
    public static ObjectiveCSelector SharedApplication { get; } = ObjectiveCSelector.Register("sharedApplication"u8);

    /// <summary>Gets <c>setActivationPolicy:</c>.</summary>
    public static ObjectiveCSelector SetActivationPolicy { get; } = ObjectiveCSelector.Register("setActivationPolicy:"u8);

    /// <summary>Gets <c>finishLaunching</c>.</summary>
    public static ObjectiveCSelector FinishLaunching { get; } = ObjectiveCSelector.Register("finishLaunching"u8);

    /// <summary>Gets <c>activate</c>.</summary>
    public static ObjectiveCSelector Activate { get; } = ObjectiveCSelector.Register("activate"u8);

    /// <summary>Gets <c>sendEvent:</c>.</summary>
    public static ObjectiveCSelector SendEvent { get; } = ObjectiveCSelector.Register("sendEvent:"u8);

    /// <summary>Gets <c>postEvent:atStart:</c>.</summary>
    public static ObjectiveCSelector PostEvent { get; } = ObjectiveCSelector.Register("postEvent:atStart:"u8);

    /// <summary>Gets <c>nextEventMatchingMask:untilDate:inMode:dequeue:</c>.</summary>
    public static ObjectiveCSelector NextEvent { get; } = ObjectiveCSelector.Register("nextEventMatchingMask:untilDate:inMode:dequeue:"u8);

    /// <summary>Gets <c>setMainMenu:</c>.</summary>
    public static ObjectiveCSelector SetMainMenu { get; } = ObjectiveCSelector.Register("setMainMenu:"u8);

    /// <summary>Gets <c>mainMenu</c>.</summary>
    public static ObjectiveCSelector MainMenu { get; } = ObjectiveCSelector.Register("mainMenu"u8);

    /// <summary>Gets <c>initWithContentRect:styleMask:backing:defer:</c>.</summary>
    public static ObjectiveCSelector InitWindow { get; } = ObjectiveCSelector.Register("initWithContentRect:styleMask:backing:defer:"u8);

    /// <summary>Gets <c>setAcceptsMouseMovedEvents:</c>.</summary>
    public static ObjectiveCSelector SetAcceptsMouseMovedEvents { get; } = ObjectiveCSelector.Register("setAcceptsMouseMovedEvents:"u8);

    /// <summary>Gets <c>setReleasedWhenClosed:</c>.</summary>
    public static ObjectiveCSelector SetReleasedWhenClosed { get; } = ObjectiveCSelector.Register("setReleasedWhenClosed:"u8);

    /// <summary>Gets <c>center</c>.</summary>
    public static ObjectiveCSelector Center { get; } = ObjectiveCSelector.Register("center"u8);

    /// <summary>Gets <c>contentView</c>.</summary>
    public static ObjectiveCSelector ContentView { get; } = ObjectiveCSelector.Register("contentView"u8);

    /// <summary>Gets <c>contentRectForFrameRect:</c>.</summary>
    public static ObjectiveCSelector ContentRectForFrameRect { get; } = ObjectiveCSelector.Register("contentRectForFrameRect:"u8);

    /// <summary>Gets <c>frame</c>.</summary>
    public static ObjectiveCSelector Frame { get; } = ObjectiveCSelector.Register("frame"u8);

    /// <summary>Gets <c>screen</c>.</summary>
    public static ObjectiveCSelector Screen { get; } = ObjectiveCSelector.Register("screen"u8);

    /// <summary>Gets <c>windowNumber</c>.</summary>
    public static ObjectiveCSelector WindowNumber { get; } = ObjectiveCSelector.Register("windowNumber"u8);

    /// <summary>Gets <c>isZoomed</c>.</summary>
    public static ObjectiveCSelector IsZoomed { get; } = ObjectiveCSelector.Register("isZoomed"u8);

    /// <summary>Gets <c>isKeyWindow</c>.</summary>
    public static ObjectiveCSelector IsKeyWindow { get; } = ObjectiveCSelector.Register("isKeyWindow"u8);

    /// <summary>Gets <c>isVisible</c>.</summary>
    public static ObjectiveCSelector IsVisible { get; } = ObjectiveCSelector.Register("isVisible"u8);

    /// <summary>Gets <c>setTitle:</c>.</summary>
    public static ObjectiveCSelector SetTitle { get; } = ObjectiveCSelector.Register("setTitle:"u8);

    /// <summary>Gets <c>makeKeyAndOrderFront:</c>.</summary>
    public static ObjectiveCSelector MakeKeyAndOrderFront { get; } = ObjectiveCSelector.Register("makeKeyAndOrderFront:"u8);

    /// <summary>Gets <c>zoom:</c>.</summary>
    public static ObjectiveCSelector Zoom { get; } = ObjectiveCSelector.Register("zoom:"u8);

    /// <summary>Gets <c>setContentSize:</c>.</summary>
    public static ObjectiveCSelector SetContentSize { get; } = ObjectiveCSelector.Register("setContentSize:"u8);

    /// <summary>Gets <c>toggleFullScreen:</c>.</summary>
    public static ObjectiveCSelector ToggleFullScreen { get; } = ObjectiveCSelector.Register("toggleFullScreen:"u8);

    /// <summary>Gets <c>close</c>.</summary>
    public static ObjectiveCSelector Close { get; } = ObjectiveCSelector.Register("close"u8);

    /// <summary>Gets <c>backingScaleFactor</c>.</summary>
    public static ObjectiveCSelector BackingScaleFactor { get; } = ObjectiveCSelector.Register("backingScaleFactor"u8);

    /// <summary>Gets <c>initWithRect:options:owner:userInfo:</c>.</summary>
    public static ObjectiveCSelector InitTrackingArea { get; } = ObjectiveCSelector.Register("initWithRect:options:owner:userInfo:"u8);

    /// <summary>Gets <c>addTrackingArea:</c>.</summary>
    public static ObjectiveCSelector AddTrackingArea { get; } = ObjectiveCSelector.Register("addTrackingArea:"u8);

    /// <summary>Gets <c>setWantsLayer:</c>.</summary>
    public static ObjectiveCSelector SetWantsLayer { get; } = ObjectiveCSelector.Register("setWantsLayer:"u8);

    /// <summary>Gets <c>setLayer:</c>.</summary>
    public static ObjectiveCSelector SetLayer { get; } = ObjectiveCSelector.Register("setLayer:"u8);

    /// <summary>Gets <c>bounds</c>.</summary>
    public static ObjectiveCSelector Bounds { get; } = ObjectiveCSelector.Register("bounds"u8);

    /// <summary>Gets <c>setContents:</c>.</summary>
    public static ObjectiveCSelector SetContents { get; } = ObjectiveCSelector.Register("setContents:"u8);

    /// <summary>Gets <c>setContentsScale:</c>.</summary>
    public static ObjectiveCSelector SetContentsScale { get; } = ObjectiveCSelector.Register("setContentsScale:"u8);

    /// <summary>Gets <c>otherEventWithType:location:modifierFlags:timestamp:windowNumber:context:subtype:data1:data2:</c>.</summary>
    public static ObjectiveCSelector OtherEvent { get; } = ObjectiveCSelector.Register("otherEventWithType:location:modifierFlags:timestamp:windowNumber:context:subtype:data1:data2:"u8);

    /// <summary>Gets <c>distantPast</c>.</summary>
    public static ObjectiveCSelector DistantPast { get; } = ObjectiveCSelector.Register("distantPast"u8);

    /// <summary>Gets <c>distantFuture</c>.</summary>
    public static ObjectiveCSelector DistantFuture { get; } = ObjectiveCSelector.Register("distantFuture"u8);

    /// <summary>Gets <c>dateWithTimeIntervalSinceNow:</c>.</summary>
    public static ObjectiveCSelector DateSinceNow { get; } = ObjectiveCSelector.Register("dateWithTimeIntervalSinceNow:"u8);

    /// <summary>Gets <c>type</c>.</summary>
    public static ObjectiveCSelector Type { get; } = ObjectiveCSelector.Register("type"u8);

    /// <summary>Gets <c>window</c>.</summary>
    public static ObjectiveCSelector Window { get; } = ObjectiveCSelector.Register("window"u8);

    /// <summary>Gets <c>screens</c>, the class method that lists the displays, the one with the menu bar first.</summary>
    public static ObjectiveCSelector Screens { get; } = ObjectiveCSelector.Register("screens"u8);

    /// <summary>Gets <c>setColorspace:</c>, which gives a Metal layer the colour space its pixels are in.</summary>
    public static ObjectiveCSelector SetColorspace { get; } = ObjectiveCSelector.Register("setColorspace:"u8);

    /// <summary>Gets <c>charactersIgnoringModifiers</c>, the character a key makes on the layout in use with no modifier but Shift held.</summary>
    public static ObjectiveCSelector CharactersIgnoringModifiers { get; } = ObjectiveCSelector.Register("charactersIgnoringModifiers"u8);

    /// <summary>Gets <c>keyCode</c>.</summary>
    public static ObjectiveCSelector KeyCode { get; } = ObjectiveCSelector.Register("keyCode"u8);

    /// <summary>Gets <c>modifierFlags</c>.</summary>
    public static ObjectiveCSelector ModifierFlags { get; } = ObjectiveCSelector.Register("modifierFlags"u8);

    /// <summary>Gets <c>characters</c>.</summary>
    public static ObjectiveCSelector Characters { get; } = ObjectiveCSelector.Register("characters"u8);

    /// <summary>Gets <c>trackingArea</c>.</summary>
    public static ObjectiveCSelector TrackingArea { get; } = ObjectiveCSelector.Register("trackingArea"u8);

    /// <summary>Gets <c>hasPreciseScrollingDeltas</c>.</summary>
    public static ObjectiveCSelector HasPreciseScrollingDeltas { get; } = ObjectiveCSelector.Register("hasPreciseScrollingDeltas"u8);

    /// <summary>Gets <c>scrollingDeltaX</c>.</summary>
    public static ObjectiveCSelector ScrollingDeltaX { get; } = ObjectiveCSelector.Register("scrollingDeltaX"u8);

    /// <summary>Gets <c>scrollingDeltaY</c>.</summary>
    public static ObjectiveCSelector ScrollingDeltaY { get; } = ObjectiveCSelector.Register("scrollingDeltaY"u8);

    /// <summary>Gets <c>locationInWindow</c>.</summary>
    public static ObjectiveCSelector LocationInWindow { get; } = ObjectiveCSelector.Register("locationInWindow"u8);

    /// <summary>Gets <c>buttonNumber</c>.</summary>
    public static ObjectiveCSelector ButtonNumber { get; } = ObjectiveCSelector.Register("buttonNumber"u8);

    /// <summary>Gets <c>generalPasteboard</c>.</summary>
    public static ObjectiveCSelector GeneralPasteboard { get; } = ObjectiveCSelector.Register("generalPasteboard"u8);

    /// <summary>Gets <c>clearContents</c>.</summary>
    public static ObjectiveCSelector ClearContents { get; } = ObjectiveCSelector.Register("clearContents"u8);

    /// <summary>Gets <c>setString:forType:</c>.</summary>
    public static ObjectiveCSelector SetStringForType { get; } = ObjectiveCSelector.Register("setString:forType:"u8);

    /// <summary>Gets <c>stringForType:</c>.</summary>
    public static ObjectiveCSelector StringForType { get; } = ObjectiveCSelector.Register("stringForType:"u8);

    /// <summary>Gets <c>set</c>.</summary>
    public static ObjectiveCSelector Set { get; } = ObjectiveCSelector.Register("set"u8);

    /// <summary>Gets <c>pointingHandCursor</c>.</summary>
    public static ObjectiveCSelector PointingHandCursor { get; } = ObjectiveCSelector.Register("pointingHandCursor"u8);

    /// <summary>Gets <c>crosshairCursor</c>.</summary>
    public static ObjectiveCSelector CrosshairCursor { get; } = ObjectiveCSelector.Register("crosshairCursor"u8);

    /// <summary>Gets <c>IBeamCursor</c>.</summary>
    public static ObjectiveCSelector IBeamCursor { get; } = ObjectiveCSelector.Register("IBeamCursor"u8);

    /// <summary>Gets <c>openHandCursor</c>.</summary>
    public static ObjectiveCSelector OpenHandCursor { get; } = ObjectiveCSelector.Register("openHandCursor"u8);

    /// <summary>Gets <c>resizeLeftRightCursor</c>.</summary>
    public static ObjectiveCSelector ResizeLeftRightCursor { get; } = ObjectiveCSelector.Register("resizeLeftRightCursor"u8);

    /// <summary>Gets <c>resizeUpDownCursor</c>.</summary>
    public static ObjectiveCSelector ResizeUpDownCursor { get; } = ObjectiveCSelector.Register("resizeUpDownCursor"u8);

    /// <summary>Gets <c>arrowCursor</c>.</summary>
    public static ObjectiveCSelector ArrowCursor { get; } = ObjectiveCSelector.Register("arrowCursor"u8);

    /// <summary>Gets <c>initWithTitle:</c>.</summary>
    public static ObjectiveCSelector InitWithTitle { get; } = ObjectiveCSelector.Register("initWithTitle:"u8);

    /// <summary>Gets <c>setAutoenablesItems:</c>.</summary>
    public static ObjectiveCSelector SetAutoenablesItems { get; } = ObjectiveCSelector.Register("setAutoenablesItems:"u8);

    /// <summary>Gets <c>setDelegate:</c>.</summary>
    public static ObjectiveCSelector SetDelegate { get; } = ObjectiveCSelector.Register("setDelegate:"u8);

    /// <summary>Gets <c>addItem:</c>.</summary>
    public static ObjectiveCSelector AddItem { get; } = ObjectiveCSelector.Register("addItem:"u8);

    /// <summary>Gets <c>setSubmenu:</c>.</summary>
    public static ObjectiveCSelector SetSubmenu { get; } = ObjectiveCSelector.Register("setSubmenu:"u8);

    /// <summary>Gets <c>removeAllItems</c>.</summary>
    public static ObjectiveCSelector RemoveAllItems { get; } = ObjectiveCSelector.Register("removeAllItems"u8);

    /// <summary>Gets <c>initWithTitle:action:keyEquivalent:</c>.</summary>
    public static ObjectiveCSelector InitMenuItem { get; } = ObjectiveCSelector.Register("initWithTitle:action:keyEquivalent:"u8);

    /// <summary>Gets <c>setKeyEquivalentModifierMask:</c>.</summary>
    public static ObjectiveCSelector SetKeyEquivalentModifierMask { get; } = ObjectiveCSelector.Register("setKeyEquivalentModifierMask:"u8);

    /// <summary>Gets <c>setTarget:</c>.</summary>
    public static ObjectiveCSelector SetTarget { get; } = ObjectiveCSelector.Register("setTarget:"u8);

    /// <summary>Gets <c>setTag:</c>.</summary>
    public static ObjectiveCSelector SetTag { get; } = ObjectiveCSelector.Register("setTag:"u8);

    /// <summary>Gets <c>tag</c>.</summary>
    public static ObjectiveCSelector Tag { get; } = ObjectiveCSelector.Register("tag"u8);

    /// <summary>Gets <c>setEnabled:</c>.</summary>
    public static ObjectiveCSelector SetEnabled { get; } = ObjectiveCSelector.Register("setEnabled:"u8);

    /// <summary>Gets <c>setState:</c>.</summary>
    public static ObjectiveCSelector SetState { get; } = ObjectiveCSelector.Register("setState:"u8);

    /// <summary>Gets <c>separatorItem</c>.</summary>
    public static ObjectiveCSelector SeparatorItem { get; } = ObjectiveCSelector.Register("separatorItem"u8);

    /// <summary>Gets <c>hide:</c>.</summary>
    public static ObjectiveCSelector Hide { get; } = ObjectiveCSelector.Register("hide:"u8);

    /// <summary>Gets <c>hideOtherApplications:</c>.</summary>
    public static ObjectiveCSelector HideOtherApplications { get; } = ObjectiveCSelector.Register("hideOtherApplications:"u8);

    /// <summary>Gets <c>unhideAllApplications:</c>.</summary>
    public static ObjectiveCSelector UnhideAllApplications { get; } = ObjectiveCSelector.Register("unhideAllApplications:"u8);

    /// <summary>Gets <c>itemChosen:</c>.</summary>
    public static ObjectiveCSelector ItemChosen { get; } = ObjectiveCSelector.Register("itemChosen:"u8);

    /// <summary>Gets <c>quitChosen:</c>.</summary>
    public static ObjectiveCSelector QuitChosen { get; } = ObjectiveCSelector.Register("quitChosen:"u8);

    /// <summary>Gets <c>menuNeedsUpdate:</c>.</summary>
    public static ObjectiveCSelector MenuNeedsUpdate { get; } = ObjectiveCSelector.Register("menuNeedsUpdate:"u8);

    /// <summary>Gets <c>setMessageText:</c>.</summary>
    public static ObjectiveCSelector SetMessageText { get; } = ObjectiveCSelector.Register("setMessageText:"u8);

    /// <summary>Gets <c>setInformativeText:</c>.</summary>
    public static ObjectiveCSelector SetInformativeText { get; } = ObjectiveCSelector.Register("setInformativeText:"u8);

    /// <summary>Gets <c>setAlertStyle:</c>.</summary>
    public static ObjectiveCSelector SetAlertStyle { get; } = ObjectiveCSelector.Register("setAlertStyle:"u8);

    /// <summary>Gets <c>addButtonWithTitle:</c>.</summary>
    public static ObjectiveCSelector AddButtonWithTitle { get; } = ObjectiveCSelector.Register("addButtonWithTitle:"u8);

    /// <summary>Gets <c>runModal</c>.</summary>
    public static ObjectiveCSelector RunModal { get; } = ObjectiveCSelector.Register("runModal"u8);

    /// <summary>Gets <c>savePanel</c>.</summary>
    public static ObjectiveCSelector SavePanel { get; } = ObjectiveCSelector.Register("savePanel"u8);

    /// <summary>Gets <c>openPanel</c>.</summary>
    public static ObjectiveCSelector OpenPanel { get; } = ObjectiveCSelector.Register("openPanel"u8);

    /// <summary>Gets <c>setNameFieldStringValue:</c>.</summary>
    public static ObjectiveCSelector SetNameFieldStringValue { get; } = ObjectiveCSelector.Register("setNameFieldStringValue:"u8);

    /// <summary>Gets <c>URL</c>.</summary>
    public static ObjectiveCSelector Url { get; } = ObjectiveCSelector.Register("URL"u8);

    /// <summary>Gets <c>URLs</c>.</summary>
    public static ObjectiveCSelector Urls { get; } = ObjectiveCSelector.Register("URLs"u8);

    /// <summary>Gets <c>path</c>.</summary>
    public static ObjectiveCSelector Path { get; } = ObjectiveCSelector.Register("path"u8);

    /// <summary>Gets <c>setCanChooseDirectories:</c>.</summary>
    public static ObjectiveCSelector SetCanChooseDirectories { get; } = ObjectiveCSelector.Register("setCanChooseDirectories:"u8);

    /// <summary>Gets <c>setCanChooseFiles:</c>.</summary>
    public static ObjectiveCSelector SetCanChooseFiles { get; } = ObjectiveCSelector.Register("setCanChooseFiles:"u8);

    /// <summary>Gets <c>setAllowsMultipleSelection:</c>.</summary>
    public static ObjectiveCSelector SetAllowsMultipleSelection { get; } = ObjectiveCSelector.Register("setAllowsMultipleSelection:"u8);

    /// <summary>Gets <c>fileURLWithPath:isDirectory:</c>.</summary>
    public static ObjectiveCSelector FileUrlWithPath { get; } = ObjectiveCSelector.Register("fileURLWithPath:isDirectory:"u8);

    /// <summary>Gets <c>setDirectoryURL:</c>.</summary>
    public static ObjectiveCSelector SetDirectoryUrl { get; } = ObjectiveCSelector.Register("setDirectoryURL:"u8);

    /// <summary>Gets <c>typeWithFilenameExtension:</c>.</summary>
    public static ObjectiveCSelector TypeWithFilenameExtension { get; } = ObjectiveCSelector.Register("typeWithFilenameExtension:"u8);

    /// <summary>Gets <c>setAllowedContentTypes:</c>.</summary>
    public static ObjectiveCSelector SetAllowedContentTypes { get; } = ObjectiveCSelector.Register("setAllowedContentTypes:"u8);

    /// <summary>Gets <c>count</c>.</summary>
    public static ObjectiveCSelector Count { get; } = ObjectiveCSelector.Register("count"u8);

    /// <summary>Gets <c>objectAtIndex:</c>.</summary>
    public static ObjectiveCSelector ObjectAtIndex { get; } = ObjectiveCSelector.Register("objectAtIndex:"u8);

    /// <summary>Gets <c>setAccessibilityElement:</c>.</summary>
    public static ObjectiveCSelector SetAccessibilityElement { get; } = ObjectiveCSelector.Register("setAccessibilityElement:"u8);

    /// <summary>Gets <c>setAccessibilityRole:</c>.</summary>
    public static ObjectiveCSelector SetAccessibilityRole { get; } = ObjectiveCSelector.Register("setAccessibilityRole:"u8);

    /// <summary>Gets <c>setAccessibilitySubrole:</c>.</summary>
    public static ObjectiveCSelector SetAccessibilitySubrole { get; } = ObjectiveCSelector.Register("setAccessibilitySubrole:"u8);

    /// <summary>Gets <c>setAccessibilityLabel:</c>.</summary>
    public static ObjectiveCSelector SetAccessibilityLabel { get; } = ObjectiveCSelector.Register("setAccessibilityLabel:"u8);

    /// <summary>Gets <c>setAccessibilityHelp:</c>.</summary>
    public static ObjectiveCSelector SetAccessibilityHelp { get; } = ObjectiveCSelector.Register("setAccessibilityHelp:"u8);

    /// <summary>Gets <c>setAccessibilityValue:</c>.</summary>
    public static ObjectiveCSelector SetAccessibilityValue { get; } = ObjectiveCSelector.Register("setAccessibilityValue:"u8);

    /// <summary>Gets <c>setAccessibilityChildren:</c>.</summary>
    public static ObjectiveCSelector SetAccessibilityChildren { get; } = ObjectiveCSelector.Register("setAccessibilityChildren:"u8);

    /// <summary>Gets <c>setAccessibilityEnabled:</c>.</summary>
    public static ObjectiveCSelector SetAccessibilityEnabled { get; } = ObjectiveCSelector.Register("setAccessibilityEnabled:"u8);

    /// <summary>Gets <c>setAccessibilityFocused:</c>.</summary>
    public static ObjectiveCSelector SetAccessibilityFocused { get; } = ObjectiveCSelector.Register("setAccessibilityFocused:"u8);

    /// <summary>Gets <c>setAccessibilitySelected:</c>.</summary>
    public static ObjectiveCSelector SetAccessibilitySelected { get; } = ObjectiveCSelector.Register("setAccessibilitySelected:"u8);

    /// <summary>Gets <c>setAccessibilityExpanded:</c>.</summary>
    public static ObjectiveCSelector SetAccessibilityExpanded { get; } = ObjectiveCSelector.Register("setAccessibilityExpanded:"u8);

    /// <summary>Gets <c>sharedWorkspace</c>.</summary>
    public static ObjectiveCSelector SharedWorkspace { get; } = ObjectiveCSelector.Register("sharedWorkspace"u8);

    /// <summary>Gets <c>isVoiceOverEnabled</c>.</summary>
    public static ObjectiveCSelector IsVoiceOverEnabled { get; } = ObjectiveCSelector.Register("isVoiceOverEnabled"u8);

    /// <summary>Gets <c>numberWithInteger:</c>.</summary>
    public static ObjectiveCSelector NumberWithInteger { get; } = ObjectiveCSelector.Register("numberWithInteger:"u8);

    /// <summary>Gets <c>dictionaryWithObject:forKey:</c>.</summary>
    public static ObjectiveCSelector DictionaryWithObject { get; } = ObjectiveCSelector.Register("dictionaryWithObject:forKey:"u8);

    /// <summary>Gets <c>arrayWithObjects:count:</c>.</summary>
    public static ObjectiveCSelector ArrayWithObjects { get; } = ObjectiveCSelector.Register("arrayWithObjects:count:"u8);

    /// <summary>Gets <c>insertText:replacementRange:</c>.</summary>
    public static ObjectiveCSelector InsertText { get; } = ObjectiveCSelector.Register("insertText:replacementRange:"u8);

    /// <summary>Gets <c>doCommandBySelector:</c>.</summary>
    public static ObjectiveCSelector DoCommand { get; } = ObjectiveCSelector.Register("doCommandBySelector:"u8);

    /// <summary>Gets <c>setMarkedText:selectedRange:replacementRange:</c>.</summary>
    public static ObjectiveCSelector SetMarkedText { get; } = ObjectiveCSelector.Register("setMarkedText:selectedRange:replacementRange:"u8);

    /// <summary>Gets <c>unmarkText</c>.</summary>
    public static ObjectiveCSelector UnmarkText { get; } = ObjectiveCSelector.Register("unmarkText"u8);

    /// <summary>Gets <c>selectedRange</c>.</summary>
    public static ObjectiveCSelector SelectedRange { get; } = ObjectiveCSelector.Register("selectedRange"u8);

    /// <summary>Gets <c>markedRange</c>.</summary>
    public static ObjectiveCSelector MarkedRange { get; } = ObjectiveCSelector.Register("markedRange"u8);

    /// <summary>Gets <c>hasMarkedText</c>.</summary>
    public static ObjectiveCSelector HasMarkedText { get; } = ObjectiveCSelector.Register("hasMarkedText"u8);

    /// <summary>Gets <c>attributedSubstringForProposedRange:actualRange:</c>.</summary>
    public static ObjectiveCSelector AttributedSubstring { get; } = ObjectiveCSelector.Register("attributedSubstringForProposedRange:actualRange:"u8);

    /// <summary>Gets <c>validAttributesForMarkedText</c>.</summary>
    public static ObjectiveCSelector ValidAttributes { get; } = ObjectiveCSelector.Register("validAttributesForMarkedText"u8);

    /// <summary>Gets <c>firstRectForCharacterRange:actualRange:</c>.</summary>
    public static ObjectiveCSelector FirstRect { get; } = ObjectiveCSelector.Register("firstRectForCharacterRange:actualRange:"u8);

    /// <summary>Gets <c>characterIndexForPoint:</c>.</summary>
    public static ObjectiveCSelector CharacterIndex { get; } = ObjectiveCSelector.Register("characterIndexForPoint:"u8);

    /// <summary>Gets <c>initWithClient:</c>.</summary>
    public static ObjectiveCSelector InitWithClient { get; } = ObjectiveCSelector.Register("initWithClient:"u8);

    /// <summary>Gets <c>initWithString:</c>.</summary>
    public static ObjectiveCSelector InitWithString { get; } = ObjectiveCSelector.Register("initWithString:"u8);

    /// <summary>Gets <c>handleEvent:</c>.</summary>
    public static ObjectiveCSelector HandleEvent { get; } = ObjectiveCSelector.Register("handleEvent:"u8);

    /// <summary>Gets <c>invalidateCharacterCoordinates</c>.</summary>
    public static ObjectiveCSelector InvalidateCharacterCoordinates { get; } = ObjectiveCSelector.Register("invalidateCharacterCoordinates"u8);

    /// <summary>Gets <c>respondsToSelector:</c>.</summary>
    public static ObjectiveCSelector RespondsToSelector { get; } = ObjectiveCSelector.Register("respondsToSelector:"u8);

    /// <summary>Gets <c>string</c>.</summary>
    public static ObjectiveCSelector String { get; } = ObjectiveCSelector.Register("string"u8);

    /// <summary>Gets <c>writeObjects:</c>.</summary>
    public static ObjectiveCSelector WriteObjects { get; } = ObjectiveCSelector.Register("writeObjects:"u8);

    /// <summary>Gets <c>fileURLWithPath:</c>.</summary>
    public static ObjectiveCSelector FileUrlWithoutKind { get; } = ObjectiveCSelector.Register("fileURLWithPath:"u8);

    /// <summary>Gets <c>pasteboardItems</c>.</summary>
    public static ObjectiveCSelector PasteboardItems { get; } = ObjectiveCSelector.Register("pasteboardItems"u8);

    /// <summary>Gets <c>URLWithString:</c>.</summary>
    public static ObjectiveCSelector UrlWithString { get; } = ObjectiveCSelector.Register("URLWithString:"u8);

    /// <summary>Gets <c>dataWithBytes:length:</c>.</summary>
    public static ObjectiveCSelector DataWithBytes { get; } = ObjectiveCSelector.Register("dataWithBytes:length:"u8);

    /// <summary>Gets <c>setData:forType:</c>.</summary>
    public static ObjectiveCSelector SetDataForType { get; } = ObjectiveCSelector.Register("setData:forType:"u8);

    /// <summary>Gets <c>dataForType:</c>.</summary>
    public static ObjectiveCSelector DataForType { get; } = ObjectiveCSelector.Register("dataForType:"u8);

    /// <summary>Gets <c>length</c>.</summary>
    public static ObjectiveCSelector Length { get; } = ObjectiveCSelector.Register("length"u8);

    /// <summary>Gets <c>bytes</c>.</summary>
    public static ObjectiveCSelector Bytes { get; } = ObjectiveCSelector.Register("bytes"u8);

    /// <summary>Gets <c>iconForFile:</c>.</summary>
    public static ObjectiveCSelector IconForFile { get; } = ObjectiveCSelector.Register("iconForFile:"u8);

    /// <summary>Gets <c>initWithPasteboardWriter:</c>.</summary>
    public static ObjectiveCSelector InitWithPasteboardWriter { get; } = ObjectiveCSelector.Register("initWithPasteboardWriter:"u8);

    /// <summary>Gets <c>setDraggingFrame:contents:</c>.</summary>
    public static ObjectiveCSelector SetDraggingFrame { get; } = ObjectiveCSelector.Register("setDraggingFrame:contents:"u8);

    /// <summary>Gets <c>autorelease</c>.</summary>
    public static ObjectiveCSelector Autorelease { get; } = ObjectiveCSelector.Register("autorelease"u8);

    /// <summary>Gets <c>beginDraggingSessionWithItems:event:source:</c>.</summary>
    public static ObjectiveCSelector BeginDraggingSession { get; } = ObjectiveCSelector.Register("beginDraggingSessionWithItems:event:source:"u8);

    /// <summary>Gets <c>draggingSession:sourceOperationMaskForDraggingContext:</c>.</summary>
    public static ObjectiveCSelector SourceOperationMask { get; } = ObjectiveCSelector.Register("draggingSession:sourceOperationMaskForDraggingContext:"u8);

    /// <summary>Gets <c>initWithData:</c>.</summary>
    public static ObjectiveCSelector InitWithData { get; } = ObjectiveCSelector.Register("initWithData:"u8);

    /// <summary>Gets <c>setApplicationIconImage:</c>.</summary>
    public static ObjectiveCSelector SetApplicationIconImage { get; } = ObjectiveCSelector.Register("setApplicationIconImage:"u8);

    /// <summary>Gets <c>release</c>.</summary>
    public static ObjectiveCSelector Release { get; } = ObjectiveCSelector.Register("release"u8);

    /// <summary>Gets the selector <c>effectiveAppearance</c>.</summary>
    public static ObjectiveCSelector EffectiveAppearance { get; } = ObjectiveCSelector.Register("effectiveAppearance"u8);

    /// <summary>Gets the selector <c>name</c>.</summary>
    public static ObjectiveCSelector Name { get; } = ObjectiveCSelector.Register("name"u8);

    /// <summary>Gets the selector <c>processInfo</c>.</summary>
    public static ObjectiveCSelector ProcessInfo { get; } = ObjectiveCSelector.Register("processInfo"u8);

    /// <summary>Gets the selector <c>preferredLanguages</c>.</summary>
    public static ObjectiveCSelector PreferredLanguages { get; } = ObjectiveCSelector.Register("preferredLanguages"u8);

    /// <summary>Gets the selector <c>firstObject</c>.</summary>
    public static ObjectiveCSelector FirstObject { get; } = ObjectiveCSelector.Register("firstObject"u8);

    /// <summary>Gets the selector <c>accessibilityDisplayShouldIncreaseContrast</c>.</summary>
    public static ObjectiveCSelector IncreaseContrast { get; } = ObjectiveCSelector.Register("accessibilityDisplayShouldIncreaseContrast"u8);

    /// <summary>Gets the selector <c>accessibilityDisplayShouldReduceMotion</c>.</summary>
    public static ObjectiveCSelector ReduceMotion { get; } = ObjectiveCSelector.Register("accessibilityDisplayShouldReduceMotion"u8);

    /// <summary>Gets the selector <c>isLowPowerModeEnabled</c>.</summary>
    public static ObjectiveCSelector IsLowPowerModeEnabled { get; } = ObjectiveCSelector.Register("isLowPowerModeEnabled"u8);

    /// <summary>Gets the selector <c>notificationCenter</c>.</summary>
    public static ObjectiveCSelector NotificationCenter { get; } = ObjectiveCSelector.Register("notificationCenter"u8);

    /// <summary>Gets the selector <c>defaultCenter</c>.</summary>
    public static ObjectiveCSelector DefaultCenter { get; } = ObjectiveCSelector.Register("defaultCenter"u8);

    /// <summary>Gets the selector <c>addObserver:selector:name:object:</c>.</summary>
    public static ObjectiveCSelector AddObserver { get; } = ObjectiveCSelector.Register("addObserver:selector:name:object:"u8);

    /// <summary>Gets the selector <c>removeObserver:</c>.</summary>
    public static ObjectiveCSelector RemoveObserver { get; } = ObjectiveCSelector.Register("removeObserver:"u8);

    /// <summary>Gets the selector <c>delegate</c>.</summary>
    public static ObjectiveCSelector Delegate { get; } = ObjectiveCSelector.Register("delegate"u8);

    /// <summary>Gets the selector <c>systemWillSleep:</c>.</summary>
    public static ObjectiveCSelector SystemWillSleep { get; } = ObjectiveCSelector.Register("systemWillSleep:"u8);

    /// <summary>Gets the selector <c>systemDidWake:</c>.</summary>
    public static ObjectiveCSelector SystemDidWake { get; } = ObjectiveCSelector.Register("systemDidWake:"u8);

    /// <summary>Gets the selector <c>systemWillPowerOff:</c>.</summary>
    public static ObjectiveCSelector SystemWillPowerOff { get; } = ObjectiveCSelector.Register("systemWillPowerOff:"u8);

    /// <summary>Gets the selector <c>screensChanged:</c>.</summary>
    public static ObjectiveCSelector ScreensChanged { get; } = ObjectiveCSelector.Register("screensChanged:"u8);

    /// <summary>Gets the selector <c>preferencesChanged:</c>.</summary>
    public static ObjectiveCSelector PreferencesChanged { get; } = ObjectiveCSelector.Register("preferencesChanged:"u8);

    /// <summary>Gets the selector <c>applicationShouldTerminate:</c>.</summary>
    public static ObjectiveCSelector ApplicationShouldTerminate { get; } = ObjectiveCSelector.Register("applicationShouldTerminate:"u8);

    /// <summary>Gets the selector <c>isMiniaturized</c>.</summary>
    public static ObjectiveCSelector IsMiniaturized { get; } = ObjectiveCSelector.Register("isMiniaturized"u8);

    /// <summary>Gets the selector <c>occlusionState</c>.</summary>
    public static ObjectiveCSelector OcclusionState { get; } = ObjectiveCSelector.Register("occlusionState"u8);

    /// <summary>Gets the selector <c>application:openURLs:</c>.</summary>
    public static ObjectiveCSelector ApplicationOpenUrls { get; } = ObjectiveCSelector.Register("application:openURLs:"u8);

    /// <summary>Gets the selector <c>replyToApplicationShouldTerminate:</c>.</summary>
    public static ObjectiveCSelector ReplyToApplicationShouldTerminate { get; } = ObjectiveCSelector.Register("replyToApplicationShouldTerminate:"u8);

    /// <summary>Gets the selector <c>accessibilityPerformPress</c>.</summary>
    public static ObjectiveCSelector AccessibilityPerformPress { get; } = ObjectiveCSelector.Register("accessibilityPerformPress"u8);

    /// <summary>Gets the selector <c>accessibilityPerformIncrement</c>.</summary>
    public static ObjectiveCSelector AccessibilityPerformIncrement { get; } = ObjectiveCSelector.Register("accessibilityPerformIncrement"u8);

    /// <summary>Gets the selector <c>accessibilityPerformDecrement</c>.</summary>
    public static ObjectiveCSelector AccessibilityPerformDecrement { get; } = ObjectiveCSelector.Register("accessibilityPerformDecrement"u8);

    /// <summary>Gets the selector <c>accessibilityStringForRange:</c>.</summary>
    public static ObjectiveCSelector AccessibilityStringForRange { get; } = ObjectiveCSelector.Register("accessibilityStringForRange:"u8);

    /// <summary>Gets the selector <c>accessibilityRangeForLine:</c>.</summary>
    public static ObjectiveCSelector AccessibilityRangeForLine { get; } = ObjectiveCSelector.Register("accessibilityRangeForLine:"u8);

    /// <summary>Gets the selector <c>accessibilityLineForIndex:</c>.</summary>
    public static ObjectiveCSelector AccessibilityLineForIndex { get; } = ObjectiveCSelector.Register("accessibilityLineForIndex:"u8);

    /// <summary>Gets the selector <c>accessibilityFrameForRange:</c>.</summary>
    public static ObjectiveCSelector AccessibilityFrameForRange { get; } = ObjectiveCSelector.Register("accessibilityFrameForRange:"u8);

    /// <summary>Gets the selector <c>accessibilityVisibleCharacterRange</c>.</summary>
    public static ObjectiveCSelector AccessibilityVisibleCharacterRange { get; } = ObjectiveCSelector.Register("accessibilityVisibleCharacterRange"u8);

    /// <summary>Gets the selector <c>accessibilitySelectedTextRange</c>.</summary>
    public static ObjectiveCSelector AccessibilitySelectedTextRange { get; } = ObjectiveCSelector.Register("accessibilitySelectedTextRange"u8);

    /// <summary>Gets the selector <c>accessibilityNumberOfCharacters</c>.</summary>
    public static ObjectiveCSelector AccessibilityNumberOfCharacters { get; } = ObjectiveCSelector.Register("accessibilityNumberOfCharacters"u8);

    /// <summary>Gets the selector <c>accessibilityIdentifier</c>.</summary>
    public static ObjectiveCSelector AccessibilityIdentifier { get; } = ObjectiveCSelector.Register("accessibilityIdentifier"u8);

    /// <summary>Gets the selector <c>setAccessibilityIdentifier:</c>.</summary>
    public static ObjectiveCSelector SetAccessibilityIdentifier { get; } = ObjectiveCSelector.Register("setAccessibilityIdentifier:"u8);

    /// <summary>Gets the selector <c>accessibilityParent</c>.</summary>
    public static ObjectiveCSelector AccessibilityParent { get; } = ObjectiveCSelector.Register("accessibilityParent"u8);

    /// <summary>Gets the selector <c>setAccessibilityFrame:</c>.</summary>
    public static ObjectiveCSelector SetAccessibilityFrame { get; } = ObjectiveCSelector.Register("setAccessibilityFrame:"u8);

    /// <summary>Gets the selector <c>setAccessibilityParent:</c>.</summary>
    public static ObjectiveCSelector SetAccessibilityParent { get; } = ObjectiveCSelector.Register("setAccessibilityParent:"u8);

    /// <summary>Gets the selector <c>accessibilityFrame</c>.</summary>
    public static ObjectiveCSelector AccessibilityFrame { get; } = ObjectiveCSelector.Register("accessibilityFrame"u8);

    /// <summary>Gets the selector <c>setAccessibilityFrameInParentSpace:</c>.</summary>
    public static ObjectiveCSelector SetAccessibilityFrameInParentSpace { get; } = ObjectiveCSelector.Register("setAccessibilityFrameInParentSpace:"u8);

    /// <summary>Gets the selector <c>setAccessibilityMinValue:</c>.</summary>
    public static ObjectiveCSelector SetAccessibilityMinValue { get; } = ObjectiveCSelector.Register("setAccessibilityMinValue:"u8);

    /// <summary>Gets the selector <c>setAccessibilityMaxValue:</c>.</summary>
    public static ObjectiveCSelector SetAccessibilityMaxValue { get; } = ObjectiveCSelector.Register("setAccessibilityMaxValue:"u8);

    /// <summary>Gets the selector <c>numberWithDouble:</c>.</summary>
    public static ObjectiveCSelector NumberWithDouble { get; } = ObjectiveCSelector.Register("numberWithDouble:"u8);

    /// <summary>Gets the selector <c>dictionaryWithObjects:forKeys:</c>.</summary>
    public static ObjectiveCSelector DictionaryWithObjectsForKeys { get; } = ObjectiveCSelector.Register("dictionaryWithObjects:forKeys:"u8);

    /// <summary>Gets the selector <c>performKeyEquivalent:</c>.</summary>
    public static ObjectiveCSelector PerformKeyEquivalent { get; } = ObjectiveCSelector.Register("performKeyEquivalent:"u8);

    /// <summary>Gets the selector <c>orderFrontStandardAboutPanel:</c>.</summary>
    public static ObjectiveCSelector OrderFrontStandardAboutPanel { get; } = ObjectiveCSelector.Register("orderFrontStandardAboutPanel:"u8);

    /// <summary>Gets the selector <c>setServicesMenu:</c>.</summary>
    public static ObjectiveCSelector SetServicesMenu { get; } = ObjectiveCSelector.Register("setServicesMenu:"u8);

    /// <summary>Gets the selector <c>setWindowsMenu:</c>.</summary>
    public static ObjectiveCSelector SetWindowsMenu { get; } = ObjectiveCSelector.Register("setWindowsMenu:"u8);

    /// <summary>Gets the selector <c>performMiniaturize:</c>.</summary>
    public static ObjectiveCSelector PerformMiniaturize { get; } = ObjectiveCSelector.Register("performMiniaturize:"u8);

    /// <summary>Gets the selector <c>performZoom:</c>.</summary>
    public static ObjectiveCSelector PerformZoom { get; } = ObjectiveCSelector.Register("performZoom:"u8);

    /// <summary>Gets the selector <c>arrangeInFront:</c>.</summary>
    public static ObjectiveCSelector ArrangeInFront { get; } = ObjectiveCSelector.Register("arrangeInFront:"u8);

    /// <summary>Gets the selector <c>isMainThread</c>.</summary>
    public static ObjectiveCSelector IsMainThread { get; } = ObjectiveCSelector.Register("isMainThread"u8);

    /// <summary>Gets the selector <c>performSelectorOnMainThread:withObject:waitUntilDone:</c>.</summary>
    public static ObjectiveCSelector PerformOnMainThread { get; } = ObjectiveCSelector.Register("performSelectorOnMainThread:withObject:waitUntilDone:"u8);

    /// <summary>Gets the selector <c>isFileURL</c>.</summary>
    public static ObjectiveCSelector IsFileUrl { get; } = ObjectiveCSelector.Register("isFileURL"u8);

    /// <summary>Gets the selector <c>absoluteString</c>.</summary>
    public static ObjectiveCSelector AbsoluteString { get; } = ObjectiveCSelector.Register("absoluteString"u8);
}
