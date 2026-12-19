// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Diagnostics;
using ReactiveUI.Primitives;

namespace HyperPresentation.Platform.Windows.Accessibility.Uia;

/// <summary>
/// Tells UI Automation what changed, so a screen reader speaks a new focus, a changed name or state, and moved text. Changes to the
/// children of an element come in bursts when a page is rebuilt, so they are gathered and sent once for each parent.
/// </summary>
[DebuggerDisplay("UiaEvents")]
[SupportedOSPlatform("windows")]
public sealed class UiaEvents : IDisposable
{
    /// <summary>The UI Automation notification kind for something that fits no other kind.</summary>
    private const int NotificationKindOther = 4;

    /// <summary>The UI Automation notification processing that keeps only the newest waiting message of an activity.</summary>
    private const int NotificationMostRecent = 3;

    /// <summary>The name screen readers know the app's spoken messages by.</summary>
    private const string AnnouncementActivity = "HyperPresentation.Status";

    /// <summary>How long structure changes are gathered before they are sent.</summary>
    private static readonly TimeSpan GatherPeriod = TimeSpan.FromMilliseconds(100);

    /// <summary>The states that change a property, with the property they change.</summary>
    private static readonly StateProperty[] StateProperties =
    [
        new(AccessibleStates.Checked | AccessibleStates.Indeterminate, UiaPropertyId.ToggleState),
        new(AccessibleStates.Expanded | AccessibleStates.Expandable, UiaPropertyId.ExpandCollapseState),
        new(AccessibleStates.Selected, UiaPropertyId.SelectionItemIsSelected),
        new(AccessibleStates.Enabled, UiaPropertyId.IsEnabled),
        new(AccessibleStates.Showing, UiaPropertyId.IsOffscreen),
        new(AccessibleStates.Editable, UiaPropertyId.ValueIsReadOnly),
    ];

    /// <summary>The elements events are raised for.</summary>
    private readonly UiaElements _elements;

    /// <summary>The parents whose children changed since the last send.</summary>
    private readonly HashSet<int> _changedParents = [];

    /// <summary>Guards <see cref="_changedParents"/>.</summary>
    private readonly Lock _gate = new();

    /// <summary>Stops listening to the tree; set once the events object is complete, so no change reaches a half-built one.</summary>
    private IDisposable? _subscription;

    /// <summary>Sends the gathered structure changes; set once the events object is complete.</summary>
    private Timer? _flush;

    /// <summary>Initializes a new instance of the <see cref="UiaEvents"/> class.</summary>
    /// <param name="elements">The elements events are raised for.</param>
    private UiaEvents(UiaElements elements) => _elements = elements;

    /// <summary>Starts raising events for the changes of a tree.</summary>
    /// <param name="elements">The elements events are raised for.</param>
    /// <returns>The events, to dispose when the elements are no longer served.</returns>
    public static UiaEvents Start(UiaElements elements)
    {
        var events = new UiaEvents(elements);
        events._flush = new(Flush, events, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);

        // The step reads the elements held here; Primitives has no state-passing SubscribeSafe yet.
        events._subscription = elements.Tree.Changes.SubscribeSafe(events.Apply, LogMessages.SignalFailures(elements.Logger));
        return events;
    }

    /// <summary>Stops listening to the tree and sending structure changes, for whichever of the two was started.</summary>
    /// <param name="subscription">The subscription to the tree, or <see langword="null"/>.</param>
    /// <param name="flush">The timer that sends structure changes, or <see langword="null"/>.</param>
    public static void Stop(IDisposable? subscription, IDisposable? flush)
    {
        subscription?.Dispose();
        flush?.Dispose();
    }

    /// <summary>Starts the wait before the gathered structure changes are sent, once the timer is made.</summary>
    /// <param name="flush">The timer, or <see langword="null"/>.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Gather(Timer? flush) => _ = flush?.Change(GatherPeriod, Timeout.InfiniteTimeSpan);

    /// <summary>Raises a notification, unless this version of Windows has no way to.</summary>
    /// <typeparam name="TState">The type of what the raise needs.</typeparam>
    /// <param name="state">What the raise needs.</param>
    /// <param name="raise">The raise.</param>
    /// <returns><see langword="true"/> when the notification was raised.</returns>
    public static bool RaiseIfSupported<TState>(TState state, Action<TState> raise)
    {
        try
        {
            raise(state);
            return true;
        }
        catch (EntryPointNotFoundException)
        {
            // Windows before 10 version 1709 has no way to speak a message that is not a property of an element.
            return false;
        }
    }

    /// <summary>Sends the structure changes gathered by the events a timer carries.</summary>
    /// <param name="state">The timer's state.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Flush(object? state) => (state as UiaEvents)?.SendStructureChanges();

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => Stop(_subscription, _flush);

    /// <summary>Sends the events for one change, given whether a client is listening.</summary>
    /// <param name="change">The change.</param>
    /// <param name="listening">Whether a UI Automation client is listening.</param>
    public void Apply(AccessibleChange change, bool listening)
    {
        if (change.Kind == AccessibleChangeKind.Removed)
        {
            _elements.Forget(change.NodeId);
        }

        if (!listening)
        {
            return;
        }

        try
        {
            Raise(change);
        }
        catch (COMException ex)
        {
            // The client or the element went away while the event was on its way; there is nobody left to tell.
            LogMessages.CarriedOn(_elements.Logger, ex, $"UI Automation event for {change.Kind} {change.NodeId} was not delivered.");
        }
    }

    /// <summary>Sends the events for one change, when a client is listening.</summary>
    /// <param name="change">The change.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void Apply(AccessibleChange change) => Apply(change, NativeMethods.UiaClientsAreListening() != 0);

    /// <summary>Raises the events for one change.</summary>
    /// <param name="change">The change.</param>
    private void Raise(AccessibleChange change)
    {
        switch (change.Kind)
        {
            case AccessibleChangeKind.Added or AccessibleChangeKind.Removed:
            {
                MarkParentChanged((change.Current ?? change.Previous)?.ParentId ?? -1);
                break;
            }

            case AccessibleChangeKind.Focus:
            {
                RaiseEvent(change.NodeId, UiaEventId.AutomationFocusChanged);
                break;
            }

            case AccessibleChangeKind.Announcement when change.Message is { } message:
            {
                RaiseAnnouncement(change.NodeId, message);
                break;
            }

            case AccessibleChangeKind.Name:
            {
                RaiseTextProperty(change, UiaPropertyId.Name);
                break;
            }

            case AccessibleChangeKind.Description:
            {
                RaiseTextProperty(change, UiaPropertyId.HelpText);
                RaiseTextProperty(change, UiaPropertyId.FullDescription);
                break;
            }

            case AccessibleChangeKind.States:
            {
                RaiseStateProperties(change);
                break;
            }

            case AccessibleChangeKind.Text:
            {
                RaiseEvent(change.NodeId, UiaEventId.TextTextChanged);
                break;
            }

            case AccessibleChangeKind.Value:
            {
                RaiseValue(change);
                break;
            }

            case AccessibleChangeKind.Caret:
            {
                RaiseEvent(change.NodeId, UiaEventId.TextTextSelectionChanged);
                break;
            }

            default:
            {
                break;
            }
        }
    }

    /// <summary>Raises the property change for a name or a description.</summary>
    /// <param name="change">The change.</param>
    /// <param name="property">The property that holds it.</param>
    private void RaiseTextProperty(AccessibleChange change, UiaPropertyId property)
    {
        var oldValue = UiaProperties.TextOf(change.Previous, property);
        var newValue = UiaProperties.TextOf(change.Current, property);
        try
        {
            RaisePropertyChanged(change.NodeId, property, oldValue, newValue);
        }
        finally
        {
            oldValue.Free();
            newValue.Free();
        }
    }

    /// <summary>Raises the property changed event for what an element is set to, as a number or as words.</summary>
    /// <param name="change">The change.</param>
    private void RaiseValue(AccessibleChange change)
    {
        if (change.Previous is not { } previous || change.Current is not { Value: { } value } current)
        {
            return;
        }

        var property = value.IsRange ? UiaPropertyId.RangeValueValue : UiaPropertyId.ValueValue;
        var before = UiaProperties.Read((int)property, previous);
        var after = UiaProperties.Read((int)property, current);
        try
        {
            RaisePropertyChanged(change.NodeId, property, before, after);
        }
        finally
        {
            before.Free();
            after.Free();
        }
    }

    /// <summary>Has a screen reader speak a message. Only the newest message of the kind is kept when several wait to be spoken.</summary>
    /// <param name="id">The element the message is about.</param>
    /// <param name="message">The words to speak.</param>
    private void RaiseAnnouncement(int id, string message)
    {
        if (_elements.Tree.Get(id) is null)
        {
            return;
        }

        var provider = NativeMethods.ComPointerOf<IRawElementProviderSimple>(_elements.Get(id));
        var words = Marshal.StringToBSTR(message);
        var activity = Marshal.StringToBSTR(AnnouncementActivity);
        try
        {
            _ = RaiseIfSupported(
                (provider, words, activity),
                static raised => _ = NativeMethods.UiaRaiseNotificationEvent(raised.provider, NotificationKindOther, NotificationMostRecent, raised.words, raised.activity));
        }
        finally
        {
            Marshal.FreeBSTR(words);
            Marshal.FreeBSTR(activity);
            _ = Marshal.Release(provider);
        }
    }

    /// <summary>Raises the property changes for the states that differ between an element's two versions.</summary>
    /// <param name="change">The change.</param>
    private void RaiseStateProperties(AccessibleChange change)
    {
        if (change.Previous is not { } previous || change.Current is not { } current)
        {
            return;
        }

        foreach (var (states, property) in StateProperties)
        {
            if ((previous.States & states) != (current.States & states))
            {
                RaisePropertyChanged(change.NodeId, property, UiaProperties.Read((int)property, previous), UiaProperties.Read((int)property, current));
            }
        }

        if ((previous.States & AccessibleStates.Selected) == 0 && (current.States & AccessibleStates.Selected) != 0)
        {
            RaiseEvent(change.NodeId, UiaEventId.SelectionItemElementSelected);
        }
    }

    /// <summary>Notes that an element's children changed, to send once the burst of changes is over.</summary>
    /// <param name="parentId">The parent's number.</param>
    private void MarkParentChanged(int parentId)
    {
        if (parentId < 0 || parentId == _elements.Tree.RootId)
        {
            return;
        }

        lock (_gate)
        {
            if (_changedParents.Add(parentId) && _changedParents.Count == 1)
            {
                Gather(_flush);
            }
        }
    }

    /// <summary>Sends the gathered structure changes. It runs on a timer thread.</summary>
    private void SendStructureChanges()
    {
        int[] parents;
        lock (_gate)
        {
            parents = [.. _changedParents];
            _changedParents.Clear();
        }

        foreach (var parent in parents)
        {
            try
            {
                RaiseStructureChanged(parent);
            }
            catch (COMException ex)
            {
                LogMessages.CarriedOn(_elements.Logger, ex, $"UI Automation structure change for {parent} was not delivered.");
            }
        }
    }

    /// <summary>Raises a structure change for the children of an element.</summary>
    /// <param name="parentId">The parent's number.</param>
    private void RaiseStructureChanged(int parentId)
    {
        if (_elements.Tree.Get(parentId) is null)
        {
            return;
        }

        var provider = NativeMethods.ComPointerOf<IRawElementProviderSimple>(_elements.Get(parentId));
        try
        {
            _ = NativeMethods.UiaRaiseStructureChangedEvent(provider, (int)StructureChangeType.ChildrenInvalidated, 0, 0);
        }
        finally
        {
            _ = Marshal.Release(provider);
        }
    }

    /// <summary>Raises an event for an element.</summary>
    /// <param name="id">The element's number.</param>
    /// <param name="eventId">The event.</param>
    private void RaiseEvent(int id, UiaEventId eventId)
    {
        if (_elements.Tree.Get(id) is null)
        {
            return;
        }

        var provider = NativeMethods.ComPointerOf<IRawElementProviderSimple>(_elements.Get(id));
        try
        {
            _ = NativeMethods.UiaRaiseAutomationEvent(provider, (int)eventId);
        }
        finally
        {
            _ = Marshal.Release(provider);
        }
    }

    /// <summary>Raises a property change for an element.</summary>
    /// <param name="id">The element's number.</param>
    /// <param name="property">The property.</param>
    /// <param name="oldValue">The value before.</param>
    /// <param name="newValue">The value after.</param>
    private void RaisePropertyChanged(int id, UiaPropertyId property, ComVariant oldValue, ComVariant newValue)
    {
        if (_elements.Tree.Get(id) is null)
        {
            return;
        }

        var provider = NativeMethods.ComPointerOf<IRawElementProviderSimple>(_elements.Get(id));
        try
        {
            _ = NativeMethods.UiaRaiseAutomationPropertyChangedEvent(provider, (int)property, oldValue, newValue);
        }
        finally
        {
            _ = Marshal.Release(provider);
        }
    }

    /// <summary>The states that change one property.</summary>
    /// <param name="States">The states.</param>
    /// <param name="Property">The property.</param>
    [DebuggerDisplay("StateProperty: {Property}")]
    private readonly record struct StateProperty(AccessibleStates States, UiaPropertyId Property);
}
