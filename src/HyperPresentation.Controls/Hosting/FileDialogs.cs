// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Diagnostics;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Hosting;

/// <summary>
/// Asks the user to choose files or a folder: with the desktop's own chooser where the platform window has one, and otherwise
/// with a drawn dialog that navigates folders, filters by <see cref="FileFilter"/>, and accepts a typed name or path.
/// </summary>
public static class FileDialogs
{
    /// <summary>Asks for files or a folder over a window when subscribed to.</summary>
    /// <param name="window">The window.</param>
    /// <param name="request">The selection requested.</param>
    /// <returns>The chosen paths, or an empty array when the user cancels.</returns>
    public static IObservable<string[]> Show(UiWindow window, FilePickerRequest request)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(request);
        return Show(window.Platform, window.Host, request);
    }

    /// <summary>Asks for files or a folder over a platform window and element host when subscribed to.</summary>
    /// <param name="platform">The platform window.</param>
    /// <param name="host">The tree's host, used when the platform window has no native chooser.</param>
    /// <param name="request">The selection requested.</param>
    /// <returns>The chosen paths, or an empty array when the user cancels.</returns>
    public static IObservable<string[]> Show(IPlatformWindow platform, ElementHost host, FilePickerRequest request)
    {
        ArgumentNullException.ThrowIfNull(platform);
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(request);
        return platform.PickPaths(request) ?? ShowDrawn(host, request);
    }

    /// <summary>Asks for files or a folder with a drawn dialog over a tree when subscribed to.</summary>
    /// <param name="host">The tree's host.</param>
    /// <param name="request">The selection requested.</param>
    /// <returns>The chosen paths, or an empty array when the user cancels.</returns>
    public static IObservable<string[]> ShowDrawn(ElementHost host, FilePickerRequest request)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(request);
        return Signal.CreateWithState<string[], DrawnFile>(new(host, request), static (shown, observer) => shown.Open(observer));
    }

    /// <summary>The controls and mutable folder listing of one open drawn file chooser.</summary>
    private sealed class DrawnState
    {
        /// <summary>The rows shown at once in the drawn folder and file list.</summary>
        private const int VisibleListRows = 8;

        /// <summary>Initializes a new instance of the <see cref="DrawnState"/> class.</summary>
        /// <param name="request">The selection requested.</param>
        /// <param name="dialog">The modal dialog that owns the child controls.</param>
        /// <param name="folderLabel">The current folder label.</param>
        /// <param name="upButton">The parent folder button.</param>
        /// <param name="list">The folder and file list.</param>
        /// <param name="entryField">The file name or path field.</param>
        /// <param name="filterBox">The file filter combo box.</param>
        internal DrawnState(
            FilePickerRequest request,
            Dialog dialog,
            Label folderLabel,
            Button upButton,
            ListView list,
            TextField entryField,
            ComboBox filterBox)
        {
            Request = request;
            Answer = new(dialog);
            FolderLabel = folderLabel;
            UpButton = upButton;
            List = list;
            EntryField = entryField;
            FilterBox = filterBox;
            Folder = FileDialogPaths.StartFolder(request.Folder);
            Filters = request.Directories ? [] : FileDialogPaths.EffectiveFilters(request.Filters);
            list.VisibleRows = VisibleListRows;
            list.IsMultiSelect = request.Multiple && request.SaveName is null && !request.Directories;
        }

        /// <summary>Gets the request.</summary>
        internal FilePickerRequest Request { get; }

        /// <summary>Gets the one-shot dialog answer tracker.</summary>
        internal DialogAnswer Answer { get; }

        /// <summary>Gets the current folder label.</summary>
        internal Label FolderLabel { get; }

        /// <summary>Gets the parent folder button.</summary>
        internal Button UpButton { get; }

        /// <summary>Gets the folder and file list.</summary>
        internal ListView List { get; }

        /// <summary>Gets the file name or path field.</summary>
        internal TextField EntryField { get; }

        /// <summary>Gets the file filter combo box.</summary>
        internal ComboBox FilterBox { get; }

        /// <summary>Gets the effective filters.</summary>
        internal FileFilter[] Filters { get; }

        /// <summary>Gets or sets the directory currently shown.</summary>
        internal string Folder { get; set; }

        /// <summary>Gets or sets the entries currently listed.</summary>
        internal List<FileDialogEntry> Entries { get; set; } = [];

        /// <summary>Gets the active file filter, or <see langword="null"/> when unfiltered.</summary>
        internal FileFilter? ActiveFilter =>
            Filters.Length == 0 ? null : Filters[Math.Clamp(FilterBox.SelectedIndex, 0, Filters.Length - 1)];
    }

    /// <summary>What a drawn file chooser shows; each subscription shows its own dialog and answers once.</summary>
    /// <param name="Host">The tree's host.</param>
    /// <param name="Request">The selection requested.</param>
    private sealed record DrawnFile(ElementHost Host, FilePickerRequest Request)
    {
        /// <summary>Builds, wires and pushes the dialog.</summary>
        /// <param name="observer">The observer waiting for the chosen paths.</param>
        /// <returns>What closes the dialog and ends the subscriptions.</returns>
        internal SingleDisposable Open(IObserver<string[]> observer)
        {
            var dialog = new Dialog { Title = FileDialogPaths.TitleOf(Request) };
            var folderLabel = new Label();
            var upButton = new Button { Text = "Up" };
            var list = new ListView();
            var entryField = new TextField { Placeholder = Request.Directories ? "Folder path" : "File name or path", Text = Request.SaveName ?? string.Empty };
            var filterBox = new ComboBox();
            var state = new DrawnState(Request, dialog, folderLabel, upButton, list, entryField, filterBox);

            var nav = new Row();
            nav.Add(upButton);
            nav.Add(folderLabel);
            dialog.Add(nav);
            dialog.Add(list);
            dialog.Add(entryField);
            AddFilters(dialog, state);

            var cancel = new Button { Text = "Cancel" };
            var accept = new Button { Text = FileDialogPaths.AcceptLabel(Request), IsDefault = true };
            var buttons = new DialogButtons();
            buttons.Add(cancel);
            buttons.Add(accept);
            dialog.Add(buttons);
            ShowFolder(state, state.Folder);

            var onError = LogMessages.SignalFailures(Host.Logger);
            var subscriptions = new MultipleDisposable
            {
                upButton.Clicked.SubscribeSafe(_ => GoUp(state), onError),
                list.SelectedIndexChanged.SubscribeSafe(index => OnRowSelected(state, index), onError),
                list.Activated.SubscribeSafe(index => OnRowActivated(state, observer, index), onError),
                filterBox.SelectedIndexChanged.SubscribeSafe(_ => ShowFolder(state, state.Folder), onError),
                accept.Clicked.SubscribeSafe(_ => Accept(state, observer), onError),
                cancel.Clicked.SubscribeSafe(_ => Finish(state, observer, []), onError),
                dialog.Closed.SubscribeSafe(_ => Finish(state, observer, []), onError),
            };
            Host.PushDialog(dialog);
            return subscriptions.DisposeWith(state.Answer.TakeDown);
        }

        /// <summary>Populates and attaches the filter combo box when filters are active.</summary>
        /// <param name="dialog">The dialog.</param>
        /// <param name="state">The dialog state.</param>
        private static void AddFilters(Dialog dialog, DrawnState state)
        {
            if (state.Filters.Length == 0)
            {
                return;
            }

            var items = new string[state.Filters.Length];
            for (var i = 0; i < items.Length; i++)
            {
                items[i] = FileDialogPaths.FormatFilter(state.Filters[i]);
            }

            state.FilterBox.Items = items;
            state.FilterBox.SelectedIndex = 0;
            dialog.Add(state.FilterBox);
        }

        /// <summary>Navigates to the parent folder when there is one.</summary>
        /// <param name="state">The dialog state.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void GoUp(DrawnState state) => ShowFolder(state, FileDialogPaths.ParentOrSelf(state.Folder));

        /// <summary>Populates the dialog for a directory.</summary>
        /// <param name="state">The dialog state.</param>
        /// <param name="folder">The directory to display.</param>
        private static void ShowFolder(DrawnState state, string folder)
        {
            state.Folder = folder;
            state.FolderLabel.Text = folder;
            state.UpButton.IsEnabled = Directory.GetParent(folder) is not null;
            var entries = FileDialogPaths.ListEntries(folder, state.Request.Directories, state.ActiveFilter);
            state.Entries = entries;
            var labels = new string[entries.Count];
            for (var i = 0; i < labels.Length; i++)
            {
                labels[i] = entries[i].Label;
            }

            state.List.Items = labels;
            state.List.CheckedIndices = [];
            state.List.SelectedIndex = -1;
        }

        /// <summary>Updates the entry text when a file row is chosen in single-file mode.</summary>
        /// <param name="state">The dialog state.</param>
        /// <param name="index">The selected row.</param>
        private static void OnRowSelected(DrawnState state, int index)
        {
            if (state.Entries[index].IsDirectory || state.List.IsMultiSelect)
            {
                return;
            }

            state.EntryField.Text = Path.GetFileName(state.Entries[index].FullPath);
        }

        /// <summary>Enters a folder row when activated, or accepts a file row.</summary>
        /// <param name="state">The dialog state.</param>
        /// <param name="observer">The observer.</param>
        /// <param name="index">The activated row.</param>
        private static void OnRowActivated(DrawnState state, IObserver<string[]> observer, int index)
        {
            if (state.Entries[index].IsDirectory)
            {
                ShowFolder(state, state.Entries[index].FullPath);
                return;
            }

            Finish(state, observer, state.List.IsMultiSelect ? ChosenMultiPaths(state, index) : [state.Entries[index].FullPath]);
        }

        /// <summary>Handles the primary accept button or Enter.</summary>
        /// <param name="state">The dialog state.</param>
        /// <param name="observer">The observer.</param>
        private static void Accept(DrawnState state, IObserver<string[]> observer)
        {
            if (state.List.SelectedIndex is >= 0 and var row && state.Entries[row].IsDirectory && state.EntryField.Text.Length == 0)
            {
                ShowFolder(state, state.Entries[row].FullPath);
                return;
            }

            var typed = state.EntryField.Text.Trim();
            if (typed.Length > 0)
            {
                AcceptTyped(state, observer, typed);
                return;
            }

            if (state.Request.Directories)
            {
                Finish(state, observer, [state.Folder]);
                return;
            }

            AcceptFromList(state, observer);
        }

        /// <summary>Resolves a typed name or path: enters an existing directory or answers with a valid target path.</summary>
        /// <param name="state">The dialog state.</param>
        /// <param name="observer">The observer.</param>
        /// <param name="typed">The trimmed text from the entry field.</param>
        private static void AcceptTyped(DrawnState state, IObserver<string[]> observer, string typed)
        {
            var rawPath = Path.GetFullPath(typed, state.Folder);
            if (Directory.Exists(rawPath))
            {
                state.EntryField.Text = string.Empty;
                ShowFolder(state, rawPath);
                return;
            }

            var saving = state.Request.SaveName is not null;
            var full = saving ? Path.GetFullPath(FileDialogPaths.ApplySaveExtension(typed, state.ActiveFilter), state.Folder) : rawPath;
            if (!state.Request.Directories && (saving || File.Exists(full)))
            {
                Finish(state, observer, [full]);
            }
        }

        /// <summary>Accepts the checked or selected files in the list when nothing was typed.</summary>
        /// <param name="state">The dialog state.</param>
        /// <param name="observer">The observer.</param>
        private static void AcceptFromList(DrawnState state, IObserver<string[]> observer)
        {
            if (state.List.IsMultiSelect)
            {
                var chosen = ChosenMultiPaths(state, -1);
                if (chosen.Length == 0)
                {
                    return;
                }

                Finish(state, observer, chosen);
                return;
            }

            if (state.List.SelectedIndex is not (>= 0 and var row) || state.Entries[row].IsDirectory)
            {
                return;
            }

            Finish(state, observer, [state.Entries[row].FullPath]);
        }

        /// <summary>Collects the checked file paths in list order, optionally including an activated row.</summary>
        /// <param name="state">The dialog state.</param>
        /// <param name="includeRow">An extra row to include, or -1.</param>
        /// <returns>The chosen file paths.</returns>
        private static string[] ChosenMultiPaths(DrawnState state, int includeRow)
        {
            var checkedSet = state.List.CheckedRows;
            var paths = new List<string>(checkedSet.Count + 1);
            for (var i = 0; i < state.Entries.Count; i++)
            {
                if (!state.Entries[i].IsDirectory && (i == includeRow || checkedSet.Contains(i)))
                {
                    paths.Add(state.Entries[i].FullPath);
                }
            }

            return [.. paths];
        }

        /// <summary>Reports the answer once and closes the dialog.</summary>
        /// <param name="state">The dialog state.</param>
        /// <param name="observer">The observer.</param>
        /// <param name="paths">The chosen paths, or empty on cancellation.</param>
        private static void Finish(DrawnState state, IObserver<string[]> observer, string[] paths)
        {
            if (!state.Answer.TryAnswer())
            {
                return;
            }

            observer.OnNext(paths);
            observer.OnCompleted();
        }
    }
}
